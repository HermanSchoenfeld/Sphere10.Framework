// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>Owns one read-only view of a buffer's bytes, which stay in place until the scope is disposed.</summary>
/// <remarks>
/// <see cref="Span"/> reads the buffer directly, so it sees later updates to the viewed range. Disposing the scope again, or disposing a copy of
/// it, does nothing. A span kept after disposal still points at the same memory, but that memory may no longer belong to the buffer. The default
/// value is an empty view whose disposal does nothing.
/// </remarks>
public readonly struct ReadOnlyBufferSpanScope : IScope {
	private readonly ReadOnlyMemory<byte> _memory;
	private readonly MemoryBuffer _memoryBuffer;
	private readonly MemoryPagedListBase<byte> _pagedList;
	private readonly IPagedListDelegate<byte> _friend;
	private readonly IPage<byte> _page;
	private readonly PageScope<byte> _pin;
	private readonly Action _close;
	private readonly StrongBox<int> _closed;

	/// <summary>Creates a view of a <see cref="MemoryBuffer"/>'s array, which the buffer counts until the view closes.</summary>
	internal ReadOnlyBufferSpanScope(MemoryBuffer memoryBuffer, ReadOnlyMemory<byte> memory) {
		Guard.ArgumentNotNull(memoryBuffer, nameof(memoryBuffer));
		_memory = memory;
		_memoryBuffer = memoryBuffer;
		_pagedList = null;
		_friend = null;
		_page = null;
		_pin = default;
		_close = null;
		_closed = new StrongBox<int>();
	}

	/// <summary>Creates a view of one pinned page of a paged buffer, which the buffer counts until the view closes.</summary>
	internal ReadOnlyBufferSpanScope(MemoryPagedListBase<byte> pagedList, IPagedListDelegate<byte> friend, IPage<byte> page, PageScope<byte> pin,
		ReadOnlyMemory<byte> memory) {
		Guard.ArgumentNotNull(pagedList, nameof(pagedList));
		Guard.ArgumentNotNull(friend, nameof(friend));
		Guard.ArgumentNotNull(page, nameof(page));
		_memory = memory;
		_memoryBuffer = null;
		_pagedList = pagedList;
		_friend = friend;
		_page = page;
		_pin = pin;
		_close = null;
		_closed = new StrongBox<int>();
	}

	/// <summary>Creates a view for a custom buffer, whose <paramref name="close"/> releases the bytes when the view is disposed.</summary>
	public ReadOnlyBufferSpanScope(ReadOnlyMemory<byte> memory, Action close) {
		Guard.ArgumentNotNull(close, nameof(close));
		_memory = memory;
		_memoryBuffer = null;
		_pagedList = null;
		_friend = null;
		_page = null;
		_pin = default;
		_close = close;
		_closed = new StrongBox<int>();
	}

	/// <summary>The viewed bytes.</summary>
	public ReadOnlySpan<byte> Span => _memory.Span;

	/// <summary>Releases the view, so that the buffer may move or drop the viewed bytes again.</summary>
	public void Dispose() {
		// Every copy of the scope shares the flag, so only the first disposal of any copy releases the view
		if (_closed is null || Interlocked.Exchange(ref _closed.Value, 1) != 0)
			return;
		if (_memoryBuffer is not null)
			_memoryBuffer.CloseView(false);
		else if (_pagedList is not null)
			PagedBufferImplementationHelper.CloseView(_pagedList, _friend, _page, _pin, false);
		else
			_close?.Invoke();
	}

	/// <summary>Disposes at once in the calling thread, as <see cref="Dispose"/> does, and returns a completed task.</summary>
	public ValueTask DisposeAsync() {
		Dispose();
		return ValueTask.CompletedTask;
	}
}
