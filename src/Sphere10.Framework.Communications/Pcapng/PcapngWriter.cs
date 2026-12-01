// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Writes one PCAPNG section to a stream: the section header, an interface description for each place packets were captured, and one
/// enhanced packet block per packet. Which packets are written, and what happens when a file is full, is its caller's decision.
/// <see cref="CreateAsync"/> writes the section header, <see cref="AddInterfaceAsync"/> returns the number later packets name their
/// interface by, and <see cref="MeasureInterface"/> and <see cref="MeasurePacket"/> say beforehand how many bytes a block takes.
/// </summary>
/// <remarks>
/// The writer builds each block as a record and <see cref="PcapngBlockSerializer"/> encodes it, in little-endian byte order, into memory.
/// The whole block then reaches the stream in one write. One block is composed at a time, so the writer's calls must follow one another.
/// Timestamps are written in units of 100 nanoseconds.
/// </remarks>
public sealed class PcapngWriter : IAsyncDisposable {
	/// <summary>The unit of the timestamps the writer records (if_tsresol): 10^-7 seconds, which is one .NET tick.</summary>
	public const byte TimestampResolution = 7;
	private readonly Stream _stream;
	private readonly bool _ownsStream;
	private readonly PcapngBlockSerializer _blockSerializer;
	private readonly MemoryStream _block;
	private readonly EndianBinaryWriter _blockWriter;

	private PcapngWriter(Stream stream, bool ownsStream) {
		// Blocks are composed in memory, in the section's byte order, before they reach the stream.
		_stream = stream;
		_ownsStream = ownsStream;
		_blockSerializer = new PcapngBlockSerializer();
		_block = new MemoryStream();
		_blockWriter = new EndianBinaryWriter(ByteOrder, _block, true);
	}

	/// <summary>The bytes written to the stream so far.</summary>
	public long Length { get; private set; }

	/// <summary>The number of interfaces described so far, which is the number the next one gets.</summary>
	public uint InterfaceCount { get; private set; }

	/// <summary>The byte order of the section the writer writes, which its blocks and the numbers in their options share.</summary>
	private static EndianBitConverter ByteOrder => EndianBitConverter.Little;

	/// <summary>Begins a section on <paramref name="stream"/> by writing its header.</summary>
	/// <param name="application">The name of the program that writes the capture, recorded in the header, or none when empty.</param>
	/// <param name="ownsStream">Whether disposing the writer disposes the stream.</param>
	public static async Task<PcapngWriter> CreateAsync(Stream stream, string application = null, bool ownsStream = true, CancellationToken cancellationToken = default) {
		// Only a stream that can take the section is accepted.
		Guard.ArgumentNotNull(stream, nameof(stream));
		Guard.Argument(stream.CanWrite, nameof(stream), "The stream must be writable.");

		// A section begins with its header.
		var writer = new PcapngWriter(stream, ownsStream);
		await writer.WriteBlockAsync(CreateSectionHeaderBlock(application), cancellationToken).ConfigureAwait(false);
		return writer;
	}

	/// <summary>Describes a place packets were captured and returns the number its packets name it by.</summary>
	/// <param name="linkType">What each packet's bytes begin with, as a PCAPNG link type (1 Ethernet, 105 IEEE 802.11, 101 raw IP).</param>
	/// <param name="name">The interface's name, such as the adapter's, or none when empty.</param>
	/// <param name="description">A longer description of the interface, or none when empty.</param>
	public async Task<uint> AddInterfaceAsync(ushort linkType, string name = null, string description = null, CancellationToken cancellationToken = default) {
		// The interface takes the next number once its description is in the stream.
		await WriteBlockAsync(CreateInterfaceBlock(linkType, name, description), cancellationToken).ConfigureAwait(false);
		return InterfaceCount++;
	}

	/// <summary>Writes one packet.</summary>
	/// <param name="interfaceId">The number <see cref="AddInterfaceAsync"/> returned for where the packet was captured.</param>
	/// <param name="timestampUtc">When the packet was captured, in UTC.</param>
	/// <param name="data">The captured bytes, beginning with what the interface's link type says.</param>
	/// <param name="originalLength">The packet's length on the network, which is larger than <paramref name="data"/> when the capture cut it short.</param>
	/// <param name="direction">Which way the packet travelled. Nothing is recorded when it is unknown.</param>
	/// <param name="comment">A note about this packet, which packet analyzers show beside it, or none when empty.</param>
	public Task WritePacketAsync(uint interfaceId, DateTime timestampUtc, byte[] data, uint originalLength,
		PcapngPacketDirection direction = PcapngPacketDirection.Unknown, string comment = null, CancellationToken cancellationToken = default) {
		// A packet names an interface its section has described.
		Guard.ArgumentNotNull(data, nameof(data));
		Guard.Argument(interfaceId < InterfaceCount, nameof(interfaceId), "Describe the interface before writing its packets.");
		return WriteBlockAsync(CreatePacketBlock(interfaceId, timestampUtc, data, originalLength, direction, comment), cancellationToken);
	}

	/// <summary>The bytes the description of an interface with this name and description takes.</summary>
	public long MeasureInterface(string name = null, string description = null) => _blockSerializer.CalculateSize(CreateInterfaceBlock(0, name, description));

	/// <summary>The bytes the block of a packet with this data, direction and comment takes.</summary>
	public long MeasurePacket(byte[] data, PcapngPacketDirection direction = PcapngPacketDirection.Unknown, string comment = null) {
		// The interface, the time and the original length take the same bytes whatever they are.
		Guard.ArgumentNotNull(data, nameof(data));
		return _blockSerializer.CalculateSize(CreatePacketBlock(0, DateTime.UnixEpoch, data, (uint)data.Length, direction, comment));
	}

	/// <summary>Hands what was written so far to the stream's own target.</summary>
	public Task FlushAsync(CancellationToken cancellationToken = default) => _stream.FlushAsync(cancellationToken);

	/// <summary>Releases the writer's memory, and closes the stream when the writer owns it or flushes it when it does not.</summary>
	public async ValueTask DisposeAsync() {
		// A borrowed stream is left open with everything written handed to it.
		_blockWriter.Dispose();
		await _block.DisposeAsync().ConfigureAwait(false);
		if (_ownsStream)
			await _stream.DisposeAsync().ConfigureAwait(false);
		else
			await _stream.FlushAsync().ConfigureAwait(false);
	}

	// Sends one block to the stream. A cancellation falls before or after the block, never between two of its fields.
	private async Task WriteBlockAsync(PcapngBlock block, CancellationToken cancellationToken) {
		// The serializer encodes the whole block into memory.
		_block.SetLength(0);
		_blockSerializer.Serialize(block, _blockWriter);

		// One write takes it to the stream.
		var length = (int)_block.Length;
		await _stream.WriteAsync(_block.GetBuffer().AsMemory(0, length), cancellationToken).ConfigureAwait(false);
		Length += length;
	}

	// Builds the header of the writer's section.
	private static PcapngSectionHeaderBlock CreateSectionHeaderBlock(string application) {
		// The section is version 1.0 and of a length that is not known in advance. The program's name is recorded when there is one.
		var options = new List<PcapngOption>();
		if (!string.IsNullOrEmpty(application))
			options.Add(PcapngOption.FromText(PcapngSectionHeaderBlock.ApplicationOption, application));
		return new PcapngSectionHeaderBlock(1, 0, PcapngSectionHeaderBlock.UnspecifiedLength, options.ToArray());
	}

	// Builds the description of one of the writer's interfaces.
	private static PcapngInterfaceDescriptionBlock CreateInterfaceBlock(ushort linkType, string name, string description) {
		// A text that is empty leaves its option out, and the unit of the timestamps is always recorded.
		var options = new List<PcapngOption>();
		if (!string.IsNullOrEmpty(name))
			options.Add(PcapngOption.FromText(PcapngInterfaceDescriptionBlock.NameOption, name));
		if (!string.IsNullOrEmpty(description))
			options.Add(PcapngOption.FromText(PcapngInterfaceDescriptionBlock.DescriptionOption, description));
		options.Add(new PcapngOption(PcapngInterfaceDescriptionBlock.TimestampResolutionOption, new[] { TimestampResolution }));

		// No capture limit is recorded, because each packet block says how much of its packet it holds.
		return new PcapngInterfaceDescriptionBlock(linkType, 0, options.ToArray());
	}

	// Builds the block of one packet.
	private static PcapngEnhancedPacketBlock CreatePacketBlock(uint interfaceId, DateTime timestampUtc, byte[] data, uint originalLength, PcapngPacketDirection direction,
		string comment) {
		// The direction goes into the packet's flags, in the section's byte order, and the comment beside it.
		var options = new List<PcapngOption>();
		if (direction != PcapngPacketDirection.Unknown)
			options.Add(new PcapngOption(PcapngEnhancedPacketBlock.FlagsOption, ByteOrder.GetBytes((uint)direction)));
		if (!string.IsNullOrEmpty(comment))
			options.Add(PcapngOption.FromText(PcapngOption.Comment, comment));

		// The time counts ticks since the Unix epoch, and a packet was at least as long on the network as what was captured of it.
		var ticks = (ulong)Math.Max(0, timestampUtc.Ticks - DateTime.UnixEpoch.Ticks);
		return new PcapngEnhancedPacketBlock(interfaceId, ticks, data, Math.Max(originalLength, (uint)data.Length), options.ToArray());
	}
}
