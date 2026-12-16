// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Sphere10.Framework.Windows;

/// <summary>Owns a remote WTS server handle. The local-current-server pseudo handle is borrowed and never closed.</summary>
/// <remarks>Disposal may come from any thread and closes the handle once. A lock guards the handle and whether it was closed.</remarks>
public sealed class WtsServerScope : IScope {
	private readonly SynchronizedObject _lock = new();
	private IntPtr _handle;
	private bool _disposed;

	public WtsServerScope(string serverName = null) {
		Guard.Argument(serverName == null || !serverName.Contains('\0'), nameof(serverName), "A server name cannot contain null characters.");
		if (string.IsNullOrEmpty(serverName) || serverName == "." || serverName.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase))
			return;
		_handle = WinAPI.WTSAPI32.WTSOpenServerW(serverName);
		if (_handle == IntPtr.Zero)
			throw new Win32Exception(Marshal.GetLastPInvokeError());
	}

	/// <summary>The server handle, zero for the local server. Reading it after disposal throws <see cref="ObjectDisposedException"/>.</summary>
	public IntPtr Handle {
		get {
			using (_lock.EnterReadScope()) {
				ObjectDisposedException.ThrowIf(_disposed, this);
				return _handle;
			}
		}
	}

	/// <summary>Closes an owned remote handle. Later calls do nothing.</summary>
	public void Dispose() {
		// The first disposal takes the handle, and closes it outside the lock
		IntPtr handle;
		using (_lock.EnterWriteScope()) {
			if (_disposed)
				return;
			_disposed = true;
			handle = _handle;
			_handle = IntPtr.Zero;
		}
		if (handle != IntPtr.Zero)
			WinAPI.WTSAPI32.WTSCloseServer(handle);
	}

	/// <summary>Disposes at once in the calling thread, as <see cref="Dispose"/> does, and returns a completed task.</summary>
	public ValueTask DisposeAsync() {
		Dispose();
		return ValueTask.CompletedTask;
	}
}
