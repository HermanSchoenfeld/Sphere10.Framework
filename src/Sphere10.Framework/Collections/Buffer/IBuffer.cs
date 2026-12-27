// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework;

public interface IBuffer : IExtendedList<byte> {

	ReadOnlySpan<byte> ReadSpan(long index, long count);

	/// <summary>Copies a range into caller-owned storage without requiring a materialized range.</summary>
	void ReadRange(long index, Span<byte> destination) => ReadSpan(index, destination.Length).CopyTo(destination);

	void AddRange(ReadOnlySpan<byte> span);

	void UpdateRange(long index, ReadOnlySpan<byte> items);

	void InsertRange(long index, ReadOnlySpan<byte> items);

	/// <summary>Opens a writable view of a range, whose writes change the buffer directly. The bytes stay in place until the view is disposed.</summary>
	/// <remarks>
	/// A paged buffer views one page at a time, so the range must lie within one page, and each open view keeps its page in the cache. While
	/// a view is open, operations that would move or drop its bytes throw <see cref="InvalidOperationException"/>. A zero-length range gives an
	/// empty view.
	/// </remarks>
	BufferSpanScope EnterSpanScope(long index, long count);

	/// <summary>Opens a read-only view of a range. The bytes stay in place until the view is disposed.</summary>
	/// <remarks>The rules of <see cref="EnterSpanScope"/> apply.</remarks>
	ReadOnlyBufferSpanScope EnterReadOnlySpanScope(long index, long count);

	/// <summary>Grows the buffer to <paramref name="totalBytes"/> bytes, whose new bytes are zeros.</summary>
	void ExpandTo(long totalBytes);

	/// <summary>Grows the buffer by <paramref name="newBytes"/> zeros.</summary>
	void ExpandBy(long newBytes);
}


public static class IBufferExtensions {

	public static ReadOnlySpan<byte> ReadSpan(this IBuffer memoryBuffer, Range range) {
		var countI = Tools.Collection.CheckNotImplemented64bitAddressingLength(memoryBuffer.Count);
		var (start, count) = range.GetOffsetAndLength(countI);
		return memoryBuffer.ReadSpan(start, count);
	}

	/// <summary>Opens a writable view of a range given as a <see cref="Range"/>.</summary>
	public static BufferSpanScope EnterSpanScope(this IBuffer memoryBuffer, Range range) {
		var countI = Tools.Collection.CheckNotImplemented64bitAddressingLength(memoryBuffer.Count);
		var (start, count) = range.GetOffsetAndLength(countI);
		return memoryBuffer.EnterSpanScope(start, count);
	}

	/// <summary>Opens a writable view from an index to the end of the buffer.</summary>
	public static BufferSpanScope EnterSpanScope(this IBuffer memoryBuffer, Index startIndex)
		=> memoryBuffer.EnterSpanScope(Range.StartAt(startIndex));

	/// <summary>Opens a read-only view of a range given as a <see cref="Range"/>.</summary>
	public static ReadOnlyBufferSpanScope EnterReadOnlySpanScope(this IBuffer memoryBuffer, Range range) {
		var countI = Tools.Collection.CheckNotImplemented64bitAddressingLength(memoryBuffer.Count);
		var (start, count) = range.GetOffsetAndLength(countI);
		return memoryBuffer.EnterReadOnlySpanScope(start, count);
	}

	/// <summary>Opens a read-only view from an index to the end of the buffer.</summary>
	public static ReadOnlyBufferSpanScope EnterReadOnlySpanScope(this IBuffer memoryBuffer, Index startIndex)
		=> memoryBuffer.EnterReadOnlySpanScope(Range.StartAt(startIndex));
}

