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
using System.Linq;
using System.Runtime.CompilerServices;

namespace Sphere10.Framework;

/// <summary>
/// A buffer whose contents are mapped onto a stream.
/// </summary>
/// <remarks>The following operations are not supported:
///  - <see cref="EnterSpanScope"/> and <see cref="EnterReadOnlySpanScope"/>
///  - <see cref="IndexOfRange"/>
/// A change made through the buffer stops the enumerations running over it, except a write that changes nothing (an empty update, insert or
/// remove, or growth by no bytes). A change made to the stream directly does not.
/// </remarks>
public class StreamMappedBuffer : RangedListBase<byte>, IBuffer {
	private readonly Stream _stream;
	private readonly int _streamOperationBlockSize;

	public StreamMappedBuffer(Stream stream)
		: this(stream, Sphere10FrameworkDefaults.DefaultBufferOperationBlockSize) {
	}

	public StreamMappedBuffer(Stream stream, int streamOperationBlockSize) {
		Guard.ArgumentNotNull(stream, nameof(stream));
		Guard.ArgumentLTE(stream.Length, int.MaxValue, nameof(stream.Length));
		Guard.ArgumentGT(streamOperationBlockSize, 0, nameof(streamOperationBlockSize));
		_stream = stream;
		_streamOperationBlockSize = streamOperationBlockSize;
	}

	public override long Count => (int)_stream.Length;

	public override void AddRange(IEnumerable<byte> items)
		=> AddRange(items as byte[] ?? items?.ToArray() ?? throw new ArgumentNullException(nameof(items)));

	public void AddRange(ReadOnlySpan<byte> span)
		=> InsertRange(Count, span);

	public override long[] IndexOfRange(IEnumerable<byte> items)
		=> throw new NotSupportedException();

	public override IEnumerable<byte> ReadRange(long index, long count)
		=> ReadArray(index, count);

	/// <summary>Fills caller-owned storage, or throws at end of stream. Override this method to customize destination reads.</summary>
	public virtual void ReadRange(long index, Span<byte> destination) {
		SeekToRead(index, destination.Length);
		_stream.ReadExactly(destination);
	}

	public ReadOnlySpan<byte> ReadSpan(long index, long count)
		=> ReadArray(index, count);

	public byte[] ReadArray(long index, long count) {
		SeekToRead(index, count);
		return _stream.ReadBytes(count);
	}

	public override void UpdateRange(long index, IEnumerable<byte> items)
		=> UpdateRange(index, items as byte[] ?? items?.ToArray() ?? throw new ArgumentNullException(nameof(items)));

	public void UpdateRange(long index, ReadOnlySpan<byte> items) {
		CheckRange(index, items.Length);
		// A write that changes nothing stops no enumeration, as on the other buffers
		if (items.IsEmpty)
			return;
		UpdateVersion();
		_stream.Seek(index, SeekOrigin.Begin);
		_stream.Write(items);
	}

	public override void InsertRange(long index, IEnumerable<byte> items)
		=> InsertRange(index, items as byte[] ?? items?.ToArray() ?? throw new ArgumentNullException(nameof(items)));

	public void InsertRange(long index, ReadOnlySpan<byte> items) {
		CheckIndex(index, true);
		if (items.IsEmpty)
			return;
		var originalCount = Count;
		ExpandBy(items.Length);
		Tools.Streams.ShiftBytes(_stream, index, originalCount - index, index + items.Length, _streamOperationBlockSize);
		_stream.Seek(index, SeekOrigin.Begin);
		_stream.Write(items);
	}

	public override void RemoveRange(long index, long count) {
		CheckRange(index, count);
		if (count == 0)
			return;
		UpdateVersion();
		var fromIndex = index + count;
		var shiftAmount = Count - fromIndex;
		Tools.Streams.ShiftBytes(_stream, fromIndex, shiftAmount, index, _streamOperationBlockSize);
		_stream.SetLength(Count - count);
	}

	/// <summary>Not supported, because the bytes stay in the stream rather than in memory.</summary>
	public BufferSpanScope EnterSpanScope(long index, long count) => throw new NotSupportedException();

	/// <summary>Not supported, because the bytes stay in the stream rather than in memory.</summary>
	public ReadOnlyBufferSpanScope EnterReadOnlySpanScope(long index, long count) => throw new NotSupportedException();

	/// <summary>Grows the buffer to <paramref name="totalBytes"/> bytes by lengthening the stream.</summary>
	/// <remarks>The new bytes hold what the stream's <see cref="Stream.SetLength"/> leaves there, which is zeros for a <see cref="MemoryStream"/>.</remarks>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="totalBytes"/> is less than the count or more than <see cref="int.MaxValue"/>.</exception>
	public void ExpandTo(long totalBytes) {
		Guard.ArgumentInRange(totalBytes, Count, int.MaxValue, nameof(totalBytes), "A buffer cannot be expanded to fewer bytes than it holds, or past 2 GB.");
		if (totalBytes == Count)
			return;
		UpdateVersion();
		_stream.SetLength(totalBytes);
	}

	/// <summary>Grows the buffer by <paramref name="newBytes"/> bytes, as <see cref="ExpandTo"/> does.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="newBytes"/> is negative.</exception>
	public void ExpandBy(long newBytes) {
		Guard.ArgumentNotNegative(newBytes, nameof(newBytes));
		ExpandTo(Count + newBytes);
	}

	private void SeekToRead(long index, long count) {
		CheckRange(index, count);
		_stream.Seek(index, SeekOrigin.Begin);
	}

}


