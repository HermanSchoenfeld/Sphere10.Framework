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
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Sphere10.Framework.Windows.Printing;

/// <summary>Says when a printer or a print job of this computer changes. It follows the print spooler's own notifications and polls nothing.</summary>
/// <remarks><see cref="Changed"/> is raised on a thread-pool thread, once for the changes that had happened by then. <see cref="Ended"/> is raised when
/// the spooler stops, after which the monitor says nothing more and a new one is needed. Dispose it to stop.</remarks>
public sealed class WindowsPrinterChangeMonitor : SyncDisposable {
	/// <summary>Raised after printers or jobs have changed.</summary>
	public event EventHandlerEx Changed;

	/// <summary>Raised once when the spooler no longer notifies, as when it stops.</summary>
	public event EventHandlerEx Ended;

	private readonly SynchronizedObject _sync = new();
	private readonly IntPtr _server;
	private readonly IntPtr _notification;
	private readonly ManualResetEvent _signal;
	private RegisteredWaitHandle _wait;
	private bool _closed;

	/// <summary>Starts to follow this computer's print server.</summary>
	/// <exception cref="Win32Exception">The spooler does not run or refuses.</exception>
	public WindowsPrinterChangeMonitor() {
		if (!WinAPI.WINSPOOL.OpenPrinterW(null, out _server, IntPtr.Zero))
			throw new Win32Exception(Marshal.GetLastWin32Error());

		// Printers being changed and jobs being added, changed and removed are what a list of them shows.
		const uint Changes = WinAPI.WINSPOOL.PRINTER_CHANGE_PRINTER | WinAPI.WINSPOOL.PRINTER_CHANGE_JOB;
		_notification = WinAPI.WINSPOOL.FindFirstPrinterChangeNotification(_server, Changes, 0, IntPtr.Zero);
		if (_notification == new IntPtr(-1)) {
			var error = Marshal.GetLastWin32Error();
			WinAPI.WINSPOOL.ClosePrinter(_server);
			throw new Win32Exception(error);
		}

		// The handle belongs to the spooler's API, which closes it, so the wait only borrows it.
		_signal = new ManualResetEvent(false);
		_signal.SafeWaitHandle.Dispose();
		_signal.SafeWaitHandle = new SafeWaitHandle(_notification, ownsHandle: false);
		Rearm();
	}

	/// <summary>Stops following the spooler.</summary>
	protected override void DisposeInternal() {
		using (_sync.EnterWriteScope()) {
			if (_closed)
				return;
			_closed = true;
			_wait?.Unregister(null);
		}

		// No wait is registered any more, so nothing reads the handles.
		WinAPI.WINSPOOL.FindClosePrinterChangeNotification(_notification);
		WinAPI.WINSPOOL.ClosePrinter(_server);
		_signal.Dispose();
	}

	private void Rearm() => _wait = ThreadPool.RegisterWaitForSingleObject(_signal, (_, _) => OnSignalled(), null, Timeout.Infinite, executeOnlyOnce: true);

	private void OnSignalled() {
		// Reading the change rearms the notification. A spooler that stopped cannot be read.
		var reading = false;
		using (_sync.EnterWriteScope()) {
			if (_closed)
				return;
			_wait.Unregister(null);
			reading = WinAPI.WINSPOOL.FindNextPrinterChangeNotification(_notification, out _, IntPtr.Zero, IntPtr.Zero);
			if (reading)
				Rearm();
		}
		if (reading)
			Changed?.Invoke();
		else
			Ended?.Invoke();
	}
}
