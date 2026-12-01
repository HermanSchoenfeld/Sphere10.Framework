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
/// A PCAPNG file that never grows beyond its maximum size and keeps the newest packets. It is written in two parts of half that size: when
/// the newer part is full the older one is deleted, and <see cref="CompleteAsync"/> joins what is left into the one file at
/// <see cref="FilePath"/>. While the file is written, the newer part is at <see cref="FilePath"/> and is a whole PCAPNG file by itself, and
/// the older part lies beside it at <see cref="OlderPartPath"/>.
/// </summary>
/// <remarks>
/// Each part describes an interface once, by its link type and name, before its first packet; the description of that first packet is the
/// one recorded. The joined file is two PCAPNG sections, which packet analyzers read as one capture. All calls must follow one another.
/// A product derives from this class to write its own packet type through <see cref="WritePacketAsync"/>.
/// </remarks>
public class BoundedPcapngFile : IAsyncDisposable {
	/// <summary>The smallest maximum size: each of the two parts then still takes the largest packet a capture usually holds.</summary>
	public const long MinimumBytes = 1024 * 1024;

	/// <summary>What the older part's path adds to <see cref="FilePath"/>.</summary>
	public const string OlderPartEnding = ".previous";
	private const int StreamBufferBytes = 64 * 1024;
	private readonly Dictionary<InterfaceKey, uint> _interfaces = new();
	private readonly long _partBytes;
	private readonly string _application;
	private PcapngWriter _writer;
	private long _partPackets;
	private long _olderPartPackets;
	private bool _hasOlderPart;
	private bool _completed;

	/// <summary>Creates a file that is not open yet. <see cref="CreateAsync"/> creates and opens one, and a derived class calls <see cref="OpenAsync"/>.</summary>
	/// <param name="path">Where the file is written. It must not exist when the file is opened.</param>
	/// <param name="maximumBytes">The most bytes the file takes, at least <see cref="MinimumBytes"/>.</param>
	/// <param name="application">The name of the program that writes the file, recorded in it; none when empty.</param>
	protected BoundedPcapngFile(string path, long maximumBytes, string application) {
		// Each part may take half the maximum.
		Guard.ArgumentNotNullOrWhitespace(path, nameof(path));
		Guard.ArgumentGTE(maximumBytes, MinimumBytes, nameof(maximumBytes), "A capture file takes at least 1 MiB.");
		FilePath = Path.GetFullPath(path);
		MaximumBytes = maximumBytes;
		_partBytes = maximumBytes / 2;
		_application = application;
	}

	/// <summary>Where the file is: its newer part while it is written, the whole file once it is completed.</summary>
	public string FilePath { get; }

	/// <summary>Where the older part lies while the file is written, once it has been full for the first time.</summary>
	public string OlderPartPath => FilePath + OlderPartEnding;

	/// <summary>The most bytes the file takes.</summary>
	public long MaximumBytes { get; }

	/// <summary>The packets written since the file was opened, including those since given up.</summary>
	public long PacketsWritten { get; private set; }

	/// <summary>The oldest packets that were given up to keep the file within its maximum size.</summary>
	public long PacketsOverwritten { get; private set; }

	/// <summary>Creates the file, which must not exist yet, and opens it.</summary>
	public static async Task<BoundedPcapngFile> CreateAsync(string path, long maximumBytes, string application = null, CancellationToken cancellationToken = default) {
		// The file exists once its first part's section header is written.
		var file = new BoundedPcapngFile(path, maximumBytes, application);
		await file.OpenAsync(cancellationToken).ConfigureAwait(false);
		return file;
	}

	/// <summary>Writes one packet, describing its interface first when this part has not described it yet. A block is never cut off halfway,
	/// so the write itself is not cancelled.</summary>
	/// <param name="linkType">What the packet's bytes begin with, as a PCAPNG link type.</param>
	/// <param name="interfaceName">The name of the place the packet was captured, such as an adapter's.</param>
	/// <param name="interfaceDescription">A longer description of that place; none when empty.</param>
	/// <param name="timestampUtc">When the packet was captured, in UTC.</param>
	/// <param name="data">The captured bytes.</param>
	/// <param name="originalLength">The packet's length on the network.</param>
	/// <param name="direction">Which way the packet travelled.</param>
	/// <param name="comment">A note about the packet; none when empty.</param>
	public async Task WritePacketAsync(ushort linkType, string interfaceName, string interfaceDescription, DateTime timestampUtc, byte[] data, uint originalLength,
		PcapngPacketDirection direction = PcapngPacketDirection.Unknown, string comment = null) {
		// Only an open file that was not ended takes packets.
		Guard.ArgumentNotNull(data, nameof(data));
		Guard.Ensure(_writer != null && !_completed, "The capture file is closed.");
		var key = new InterfaceKey(linkType, interfaceName);

		// A packet that would take the newer part beyond its half starts the next part, which describes its interfaces afresh.
		var needed = _writer.MeasurePacket(data, direction, comment) + (_interfaces.ContainsKey(key) ? 0 : _writer.MeasureInterface(interfaceName, interfaceDescription));
		if (_partPackets > 0 && _writer.Length + needed > _partBytes)
			await StartNextPartAsync().ConfigureAwait(false);

		// The packet names its interface by the number this part gave it.
		if (!_interfaces.TryGetValue(key, out var interfaceId)) {
			interfaceId = await _writer.AddInterfaceAsync(linkType, interfaceName, interfaceDescription).ConfigureAwait(false);
			_interfaces.Add(key, interfaceId);
		}
		await _writer.WritePacketAsync(interfaceId, timestampUtc, data, originalLength, direction, comment).ConfigureAwait(false);
		_partPackets++;
		PacketsWritten++;
	}

	/// <summary>Hands the packets written so far to the operating system, so that the newer part can be read while the file is written.</summary>
	public virtual Task FlushAsync() => _writer == null ? Task.CompletedTask : _writer.FlushAsync();

	/// <summary>Ends the file: the older part and the newer one become the one file at <see cref="FilePath"/>, oldest packets first.</summary>
	public virtual async Task CompleteAsync(CancellationToken cancellationToken = default) {
		// A file is completed once, and one that never filled its first part is whole already.
		if (_completed)
			return;
		_completed = true;
		await CloseWriterAsync().ConfigureAwait(false);
		if (!_hasOlderPart)
			return;

		// The older part's packets come first: the newer part is appended to it, and the joined file takes the file's name.
		cancellationToken.ThrowIfCancellationRequested();
		using (var newer = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read, StreamBufferBytes, FileOptions.SequentialScan))
			Tools.FileSystem.AppendAllBytes(OlderPartPath, newer);
		Tools.FileSystem.MoveFile(OlderPartPath, FilePath, true);
		_hasOlderPart = false;
	}

	/// <summary>Closes the file and deletes it with its older part, as for a capture that never started.</summary>
	public virtual async Task DeleteAsync() {
		// Nothing is written after this.
		_completed = true;
		await CloseWriterAsync().ConfigureAwait(false);
		Tools.FileSystem.DeleteFile(FilePath);
		Tools.FileSystem.DeleteFile(OlderPartPath);
	}

	/// <summary>Closes the file as it is. A file that was not completed leaves its parts, each a whole PCAPNG file.</summary>
	public virtual async ValueTask DisposeAsync() => await CloseWriterAsync().ConfigureAwait(false);

	/// <summary>Creates the file's first part, which must not exist yet, and writes its section header.</summary>
	protected Task OpenAsync(CancellationToken cancellationToken = default) => OpenPartAsync(cancellationToken);

	// The part that was the newer one becomes the older one, replacing what was the older one, whose packets are given up.
	private async Task StartNextPartAsync() {
		// The newer part is closed whole before it is renamed.
		await CloseWriterAsync().ConfigureAwait(false);
		Tools.FileSystem.MoveFile(FilePath, OlderPartPath, true);
		PacketsOverwritten += _olderPartPackets;
		_olderPartPackets = _partPackets;
		_hasOlderPart = true;
		await OpenPartAsync(CancellationToken.None).ConfigureAwait(false);
	}

	// Creates a part that others may read while it is written, and writes its section header.
	private async Task OpenPartAsync(CancellationToken cancellationToken) {
		// A part that cannot take its header is closed again.
		var stream = new FileStream(FilePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read, StreamBufferBytes, FileOptions.Asynchronous | FileOptions.SequentialScan);
		try {
			_writer = await PcapngWriter.CreateAsync(stream, _application, true, cancellationToken).ConfigureAwait(false);
		} catch {
			await stream.DisposeAsync().ConfigureAwait(false);
			throw;
		}

		// A new part describes its interfaces afresh.
		_interfaces.Clear();
		_partPackets = 0;
	}

	// Closes the part being written, if any.
	private async Task CloseWriterAsync() {
		// The writer owns its stream, so disposing it closes the part.
		var writer = _writer;
		_writer = null;
		if (writer != null)
			await writer.DisposeAsync().ConfigureAwait(false);
	}

	#region Inner Types

	/// <summary>What one interface description of a part stands for: a link type at a named place.</summary>
	private readonly record struct InterfaceKey(ushort LinkType, string Name);

	#endregion
}
