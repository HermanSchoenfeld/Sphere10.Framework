// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;

namespace Sphere10.Framework.Windows;

/// <summary>Owns memory returned by WTS APIs; this allocation must be freed by WTSFreeMemory.</summary>
/// <remarks>Disposal may come from any thread and frees the memory once. A lock guards the pointer and whether it was freed.</remarks>
public sealed class WtsMemoryScope : IScope {
	private readonly SynchronizedObject _lock = new();
	private IntPtr _memory;
	private bool _disposed;

	public WtsMemoryScope(IntPtr memory) => _memory = memory;

	/// <summary>The owned memory. Reading it after disposal throws <see cref="ObjectDisposedException"/>.</summary>
	public IntPtr Pointer {
		get {
			using (_lock.EnterReadScope()) {
				ObjectDisposedException.ThrowIf(_disposed, this);
				return _memory;
			}
		}
	}

	/// <summary>Frees the memory. Later calls do nothing.</summary>
	public void Dispose() {
		// The first disposal takes the memory, and frees it outside the lock
		IntPtr memory;
		using (_lock.EnterWriteScope()) {
			if (_disposed)
				return;
			_disposed = true;
			memory = _memory;
			_memory = IntPtr.Zero;
		}
		if (memory != IntPtr.Zero)
			WinAPI.WTSAPI32.WTSFreeMemory(memory);
	}

	/// <summary>Disposes at once in the calling thread, as <see cref="Dispose"/> does, and returns a completed task.</summary>
	public ValueTask DisposeAsync() {
		Dispose();
		return ValueTask.CompletedTask;
	}
}
