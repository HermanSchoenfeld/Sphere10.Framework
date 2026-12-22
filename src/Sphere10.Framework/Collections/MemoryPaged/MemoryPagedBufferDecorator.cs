// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework;

public abstract class MemoryPagedBufferDecorator<TMemoryPagedBuffer> : MemoryPagedListDecorator<byte, TMemoryPagedBuffer>, IMemoryPagedBuffer
	where TMemoryPagedBuffer : IMemoryPagedBuffer {

	protected MemoryPagedBufferDecorator(TMemoryPagedBuffer internalBuffer)
		: base(internalBuffer) {
	}

	IReadOnlyList<IBufferPage> IMemoryPagedBuffer.Pages => InternalCollection.Pages;

	public virtual void AddRange(ReadOnlySpan<byte> span) => InternalCollection.AddRange(span);

	/// <summary>Opens a writable view through the decorated buffer, whose page events reach this decorator.</summary>
	public virtual BufferSpanScope EnterSpanScope(long index, long count) => InternalCollection.EnterSpanScope(index, count);

	/// <summary>Opens a read-only view through the decorated buffer, whose page events reach this decorator.</summary>
	public virtual ReadOnlyBufferSpanScope EnterReadOnlySpanScope(long index, long count) => InternalCollection.EnterReadOnlySpanScope(index, count);

	public virtual void InsertRange(long index, ReadOnlySpan<byte> items) => InternalCollection.InsertRange(index, items);

	public virtual ReadOnlySpan<byte> ReadSpan(long index, long count) => InternalCollection.ReadSpan(index, count);

	public virtual void ReadRange(long index, Span<byte> destination) => ReadSpan(index, destination.Length).CopyTo(destination);

	public virtual void UpdateRange(long index, ReadOnlySpan<byte> items) => InternalCollection.UpdateRange(index, items);

	public virtual void ExpandTo(long totalBytes) => InternalCollection.ExpandTo(totalBytes);

	public virtual void ExpandBy(long newBytes) => InternalCollection.ExpandBy(newBytes);

}


public abstract class MemoryPagedBufferDecorator : MemoryPagedBufferDecorator<IMemoryPagedBuffer> {
	protected MemoryPagedBufferDecorator(IMemoryPagedBuffer internalBuffer)
		: base(internalBuffer) {
	}
}

