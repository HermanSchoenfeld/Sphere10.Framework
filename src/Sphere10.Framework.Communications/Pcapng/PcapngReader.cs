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
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Reads the packets of a PCAPNG stream, block after block: its sections one after another, each in its own byte order and with its own
/// interface descriptions, and the enhanced and simple packet blocks in them. Other blocks are passed over. The packets' bytes are handed
/// back as they are, and decoding them is the caller's. The stream is borrowed and read forward only.
/// </summary>
/// <remarks>
/// Each block is read from the stream whole and decoded by <see cref="PcapngBlockSerializer"/>. The reader keeps what a section header and
/// an interface description mean for the packets after them. A stream that ends in the middle of a block ends the read after its last
/// whole packet (<see cref="PcapngReadEnd.CutShort"/>), so that a capture cut short while it was written still shows what it holds. A
/// block that contradicts the format is refused with an <see cref="InvalidDataException"/> instead.
/// </remarks>
public sealed class PcapngReader {
	/// <summary>The largest block the reader accepts. A block that claims more is taken for a damaged file.</summary>
	public const int MaximumBlockBytes = 1024 * 1024;

	/// <summary>The timestamp unit of an interface that records none (if_tsresol): microseconds.</summary>
	public const byte DefaultTimestampResolution = 6;
	private const ushort SupportedMajorVersion = 1;
	private const uint DirectionMask = 3;
	private readonly Stream _stream;
	private readonly long _maximumBytes;
	private readonly PcapngBlockSerializer _blockSerializer;

	/// <summary>Creates a reader over a stream that holds PCAPNG.</summary>
	/// <param name="stream">The PCAPNG bytes, positioned at a section header.</param>
	/// <param name="maximumBytes">The most bytes to read. The read ends before the first block that would go beyond them.</param>
	public PcapngReader(Stream stream, long maximumBytes = long.MaxValue) {
		// Only a stream that can be read, and a limit that is not negative, are accepted.
		Guard.ArgumentNotNull(stream, nameof(stream));
		Guard.Argument(stream.CanRead, nameof(stream), "The stream must be readable.");
		Guard.ArgumentGTE(maximumBytes, 0L, nameof(maximumBytes));
		_stream = stream;
		_maximumBytes = maximumBytes;
		_blockSerializer = new PcapngBlockSerializer();
	}

	/// <summary>The bytes of the whole blocks read so far.</summary>
	public long BytesRead { get; private set; }

	/// <summary>Why the read ended, once it has.</summary>
	public PcapngReadEnd End { get; private set; }

	/// <summary>Reads the stream's packets in the order it holds them, each as soon as its block has been read.</summary>
	public async IAsyncEnumerable<PcapngPacket> ReadPacketsAsync([EnumeratorCancellation] CancellationToken cancellationToken = default) {
		// A read begins without a section, so the first block must be a section header, which brings the byte order.
		var interfaces = new List<PcapngInterface>();
		EndianBitConverter byteOrder = null;
		using var block = new MemoryStream();
		End = PcapngReadEnd.NotEnded;
		while (true) {
			// The read ends before a block that would go beyond the byte limit.
			cancellationToken.ThrowIfCancellationRequested();
			if (BytesRead + PcapngBlockSerializer.PrefixBytes > _maximumBytes) {
				End = PcapngReadEnd.ByteLimit;
				yield break;
			}

			// A stream that ends between two blocks ends the read cleanly, and one that ends inside a block was cut short.
			block.SetLength(PcapngBlockSerializer.PrefixBytes);
			var prefix = block.GetBuffer().AsMemory(0, PcapngBlockSerializer.PrefixBytes);
			var prefixRead = await _stream.ReadAtLeastAsync(prefix, prefix.Length, false, cancellationToken).ConfigureAwait(false);
			if (prefixRead < prefix.Length) {
				End = prefixRead == 0 ? PcapngReadEnd.EndOfStream : PcapngReadEnd.CutShort;
				yield break;
			}

			// A file may hold several sections one after another, each in its own byte order.
			byteOrder = PcapngBlockSerializer.ReadSectionByteOrder(prefix.Span) ?? byteOrder;
			if (byteOrder == null)
				throw new InvalidDataException("PCAPNG must begin with a section header.");

			// The block's declared length says how much more of the stream it takes. A length the format cannot have is a damaged file.
			var length = PcapngBlockSerializer.ReadTotalLength(prefix.Span, byteOrder);
			if (length < PcapngBlockSerializer.PrefixBytes || length % PcapngFormat.Alignment != 0 || length > MaximumBlockBytes)
				throw new InvalidDataException("PCAPNG block size exceeds safe bounds or is invalid.");
			if (BytesRead + length > _maximumBytes) {
				End = PcapngReadEnd.ByteLimit;
				yield break;
			}
			block.SetLength(length);
			var rest = block.GetBuffer().AsMemory(PcapngBlockSerializer.PrefixBytes, (int)length - PcapngBlockSerializer.PrefixBytes);
			if (await _stream.ReadAtLeastAsync(rest, rest.Length, false, cancellationToken).ConfigureAwait(false) < rest.Length) {
				End = PcapngReadEnd.CutShort;
				yield break;
			}
			BytesRead += length;

			// The serializer decodes the whole block, and only a packet block gives a packet.
			var packet = Interpret(DeserializeBlock(block, byteOrder), byteOrder, interfaces);
			if (packet != null)
				yield return packet;
		}
	}

	// Decodes the block the buffer holds, in the byte order of its section.
	private PcapngBlock DeserializeBlock(MemoryStream block, EndianBitConverter byteOrder) {
		// The buffer is the reader's own and stays open for the next block.
		block.Position = 0;
		using var reader = new EndianBinaryReader(byteOrder, block, true);
		return _blockSerializer.Deserialize(reader);
	}

	// Takes what a block means for the read. Returns the packet of a packet block and null for every other block.
	private static PcapngPacket Interpret(PcapngBlock block, EndianBitConverter byteOrder, List<PcapngInterface> interfaces) {
		// A section header begins a section, which numbers its interfaces afresh, and an interface description adds the next one.
		switch (block) {
			case PcapngSectionHeaderBlock sectionHeader:
				if (sectionHeader.MajorVersion != SupportedMajorVersion)
					throw new InvalidDataException("Unsupported PCAPNG section version.");
				interfaces.Clear();
				return null;
			case PcapngInterfaceDescriptionBlock interfaceDescription:
				interfaces.Add(ToInterface(interfaceDescription, byteOrder));
				return null;
			case PcapngEnhancedPacketBlock enhancedPacket:
				return ToPacket(enhancedPacket, byteOrder, interfaces);
			case PcapngSimplePacketBlock simplePacket:
				return ToPacket(simplePacket, interfaces);
			default:
				return null;
		}
	}

	// Reads an interface's name, description and timestamp unit out of its description's options.
	private static PcapngInterface ToInterface(PcapngInterfaceDescriptionBlock block, EndianBitConverter byteOrder) {
		// An interface that records no unit counts microseconds, and one that records no offset counts from the epoch itself.
		var name = string.Empty;
		var description = string.Empty;
		var resolution = DefaultTimestampResolution;
		var offsetSeconds = 0L;

		// A later option replaces an earlier one of the same code. A value of another length than its meaning has is passed over.
		foreach (var option in block.Options)
			switch (option.Code) {
				case PcapngInterfaceDescriptionBlock.NameOption when option.Value.Length > 0:
					name = option.ToText();
					break;
				case PcapngInterfaceDescriptionBlock.DescriptionOption when option.Value.Length > 0:
					description = option.ToText();
					break;
				case PcapngInterfaceDescriptionBlock.TimestampResolutionOption when option.Value.Length == sizeof(byte):
					resolution = option.Value[0];
					break;
				case PcapngInterfaceDescriptionBlock.TimestampOffsetOption when option.Value.Length == sizeof(long):
					offsetSeconds = byteOrder.ToInt64(option.Value);
					break;
			}
		return new PcapngInterface(block.LinkType, block.SnapLength, name, description, resolution, offsetSeconds);
	}

	// Gives an enhanced packet its interface, its time, its direction and its comment.
	private static PcapngPacket ToPacket(PcapngEnhancedPacketBlock block, EndianBitConverter byteOrder, List<PcapngInterface> interfaces) {
		// A packet belongs to an interface its section has described.
		if (block.InterfaceId >= interfaces.Count)
			throw new InvalidDataException("PCAPNG packet refers to an unknown interface.");
		var description = interfaces[(int)block.InterfaceId];

		// The two lowest bits of the flags say which way the packet travelled, and any other value there leaves the direction as it was.
		var direction = PcapngPacketDirection.Unknown;
		var comment = string.Empty;
		foreach (var option in block.Options)
			switch (option.Code) {
				case PcapngEnhancedPacketBlock.FlagsOption when option.Value.Length == sizeof(uint):
					direction = (PcapngPacketDirection)(byteOrder.ToUInt32(option.Value) & DirectionMask) switch {
						PcapngPacketDirection.Inbound => PcapngPacketDirection.Inbound,
						PcapngPacketDirection.Outbound => PcapngPacketDirection.Outbound,
						_ => direction
					};
					break;
				case PcapngOption.Comment when option.Value.Length > 0:
					comment = option.ToText();
					break;
			}
		return new PcapngPacket(block.InterfaceId, description, ConvertTimestamp(block.Timestamp, description), block.Data, block.OriginalLength, direction, comment);
	}

	// Gives a simple packet the section's first interface, whose capture limit says how many of the packet's bytes the block holds. Such a
	// packet has no time.
	private static PcapngPacket ToPacket(PcapngSimplePacketBlock block, List<PcapngInterface> interfaces) {
		// Without an interface there is nothing that says what the packet's bytes begin with.
		if (interfaces.Count == 0)
			throw new InvalidDataException("Invalid PCAPNG simple packet block.");
		var captured = interfaces[0].SnapLength == 0 ? block.OriginalLength : Math.Min(block.OriginalLength, interfaces[0].SnapLength);

		// What the block holds beyond those bytes can only be the zeros that bring them to a multiple of four.
		if (captured > block.Data.Length || block.Data.Length - captured >= PcapngFormat.Alignment)
			throw new InvalidDataException("Simple packet length does not match its interface capture limit and padding.");
		return new PcapngPacket(0, interfaces[0], null, block.Data.SubArray(0, (int)captured), block.OriginalLength, PcapngPacketDirection.Unknown, string.Empty);
	}

	// Converts a packet's timestamp into a time. Returns null for a time beyond what a DateTime holds.
	private static DateTime? ConvertTimestamp(ulong timestamp, PcapngInterface description) {
		// A decimal resolution down to a .NET tick (100 nanoseconds) converts exactly. A finer or a binary one goes through seconds, which
		// rounds to about a quarter of a microsecond.
		var exponent = description.TimestampResolution & 0x7F;
		var decimalResolution = (description.TimestampResolution & 0x80) == 0;
		var ticksPerUnit = decimalResolution && exponent <= 7 ? (ulong)Math.Pow(10, 7 - exponent) : 0;
		var exact = ticksPerUnit > 0 && timestamp <= (ulong)long.MaxValue / ticksPerUnit;
		var units = Math.Pow(decimalResolution ? 10 : 2, exponent);

		// A time that does not fit a DateTime leaves the packet without one.
		DateTime? result = null;
		Tools.Exceptions.ExecuteCapturingException<ArgumentOutOfRangeException>(() => result = exact
			? DateTime.UnixEpoch.AddSeconds(description.TimestampOffsetSeconds).AddTicks((long)(timestamp * ticksPerUnit))
			: DateTime.UnixEpoch.AddSeconds(timestamp / units + description.TimestampOffsetSeconds), out _);
		return result;
	}
}
