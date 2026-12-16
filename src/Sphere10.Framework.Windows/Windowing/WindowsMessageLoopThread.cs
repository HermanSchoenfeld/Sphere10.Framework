// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace Sphere10.Framework.Windows;

/// <summary>A dedicated thread that runs a native message loop and the work posted to it, in the order posted.</summary>
/// <remarks>
/// <para>
/// Objects that must live on one thread with a message loop, such as native windows, magnifier windows and out-of-context
/// window-event hooks, can live here instead of on the user-interface thread, which then never waits for them. Create them in
/// posted work and use them only there. <see cref="Context"/> is the thread's synchronization context: pass it to anything that
/// publishes to its owner's context, such as a <see cref="DisplayFrameClock"/>.
/// </para>
/// <para>
/// The constructor returns once the loop is ready. Work that throws is reported through <see cref="UnhandledException"/> on the
/// loop thread and the loop carries on; without a subscriber the exception ends the thread as it would any other. Disposal runs
/// the work already posted, ends the loop and waits for the thread for at most <see cref="ShutdownTimeout"/>; the thread is a
/// background thread, so one that is held up cannot keep the process alive. Work posted after the loop ended is refused with an
/// <see cref="ObjectDisposedException"/>. Disposing from the loop's own work ends the loop after that work returns.
/// </para>
/// </remarks>
public sealed class WindowsMessageLoopThread : SyncDisposable {
	/// <summary>Raised on the loop thread when posted work threw; the loop continues with the next work.</summary>
	public event EventHandlerEx<Exception> UnhandledException;

	// Window messages dispatched between two turns of posted work, so a steady supply of messages cannot hold posted work back.
	private const int MessagesPerTurn = 256;
	// The queue's own scope also guards whether the loop is stopping or has ended.
	private readonly SynchronizedQueue<(SendOrPostCallback Callback, object State)> _work = new();
	private readonly AutoResetEvent _wake = new(false);
	private readonly Thread _thread;
	private bool _stopping;
	private bool _ended;

	/// <summary>Starts the thread and returns once its message loop accepts work.</summary>
	public WindowsMessageLoopThread(string name) {
		Guard.ArgumentNotNullOrWhitespace(name, nameof(name));
		Context = new LoopSynchronizationContext(this);
		using var ready = new ManualResetEventSlim();
		_thread = new Thread(() => Run(ready)) { IsBackground = true, Name = name };
		_thread.SetApartmentState(ApartmentState.STA);
		_thread.Start();
		ready.Wait();
	}

	/// <summary>The loop thread's synchronization context: posting queues work for the loop, sending runs it there and waits.</summary>
	public SynchronizationContext Context { get; }

	/// <summary>The managed identifier of the loop thread.</summary>
	public int ManagedThreadId => _thread.ManagedThreadId;

	/// <summary>Whether the caller is running on the loop thread.</summary>
	public bool IsCurrentThread => Environment.CurrentManagedThreadId == _thread.ManagedThreadId;

	/// <summary>How long disposal waits for the thread to end. Ten seconds by default.</summary>
	public TimeSpan ShutdownTimeout { get; set; } = TimeSpan.FromSeconds(10);

	/// <summary>Queues work for the loop thread and returns at once.</summary>
	public void Post(Action action) {
		Guard.ArgumentNotNull(action, nameof(action));
		Enqueue(static state => ((Action)state)(), action);
	}

	protected override void DisposeInternal() {
		using (_work.EnterWriteScope())
			_stopping = true;
		_wake.Set();
		// The loop's own work cannot wait for the loop: it ends once that work returns.
		if (!IsCurrentThread && _thread.Join(ShutdownTimeout))
			_wake.Dispose();
	}

	private void Enqueue(SendOrPostCallback callback, object state) {
		using (_work.EnterWriteScope()) {
			ObjectDisposedException.ThrowIf(_ended, this);
			_work.Enqueue((callback, state));
		}
		_wake.Set();
	}

	private void Run(ManualResetEventSlim ready) {
		// Windows creates a thread's message queue at its first message call, which must precede anything posted to its windows
		WinAPI.USER32.PeekMessageW(out _, IntPtr.Zero, 0, 0, WinAPI.USER32.PM_NOREMOVE);
		SynchronizationContext.SetSynchronizationContext(Context);
		var handles = Marshal.AllocHGlobal(IntPtr.Size);
		try {
			Marshal.WriteIntPtr(handles, _wake.SafeWaitHandle.DangerousGetHandle());
			ready.Set();
			while (true) {
				ExecuteQueuedWork();
				DispatchMessages();
				using (_work.EnterWriteScope()) {
					if (_work.Count > 0)
						continue;
					if (_stopping) {
						_ended = true;
						return;
					}
				}
				// Posted work signals the event; window messages and events of other threads satisfy the input mask
				if (WinAPI.USER32.MsgWaitForMultipleObjectsEx(1, handles, uint.MaxValue, WinAPI.USER32.QS_ALLINPUT, WinAPI.USER32.MWMO_INPUTAVAILABLE) == uint.MaxValue)
					throw new Win32Exception(Marshal.GetLastPInvokeError(), "The message loop thread could not wait for work.");
			}
		} finally {
			using (_work.EnterWriteScope())
				_ended = true;
			Marshal.FreeHGlobal(handles);
		}
	}

	// Runs the work that was queued when the turn began; work it posts itself waits for the next turn, after the window messages.
	private void ExecuteQueuedWork() {
		// Each count and dequeue takes the queue's scope by itself, and the work runs outside it
		for (var count = _work.Count; count > 0; count--) {
			var item = _work.Dequeue();
			try {
				item.Callback(item.State);
			} catch (Exception error) {
				if (UnhandledException == null)
					ExceptionDispatchInfo.Capture(error).Throw();
				NotifyUnhandledException(error);
			}
		}
	}

	// Dispatching is also what delivers out-of-context window events to the hooks installed on this thread.
	private void DispatchMessages() {
		for (var remaining = MessagesPerTurn; remaining > 0 && WinAPI.USER32.PeekMessageW(out var message, IntPtr.Zero, 0, 0, WinAPI.USER32.PM_REMOVE); remaining--) {
			if (message.Message == WinAPI.USER32.WM_QUIT) {
				using (_work.EnterWriteScope())
					_stopping = true;
				continue;
			}
			WinAPI.USER32.TranslateMessage(ref message);
			WinAPI.USER32.DispatchMessageW(ref message);
		}
	}

	private void NotifyUnhandledException(Exception error) => UnhandledException?.Invoke(error);

	#region Inner Types

	// Posting queues for the loop. Sending from the loop's own work runs at once; from another thread it waits for the loop.
	private sealed class LoopSynchronizationContext : SynchronizationContext {
		private readonly WindowsMessageLoopThread _owner;

		public LoopSynchronizationContext(WindowsMessageLoopThread owner) => _owner = owner;

		public override void Post(SendOrPostCallback callback, object state) {
			Guard.ArgumentNotNull(callback, nameof(callback));
			_owner.Enqueue(callback, state);
		}

		public override void Send(SendOrPostCallback callback, object state) {
			Guard.ArgumentNotNull(callback, nameof(callback));
			if (_owner.IsCurrentThread) {
				callback(state);
				return;
			}
			// The caller receives what the work threw, as it would from a direct call
			ExceptionDispatchInfo failure = null;
			using var completed = new ManualResetEventSlim();
			_owner.Enqueue(_ => {
				try {
					callback(state);
				} catch (Exception error) {
					failure = ExceptionDispatchInfo.Capture(error);
				} finally {
					completed.Set();
				}
			}, null);
			completed.Wait();
			failure?.Throw();
		}

		public override SynchronizationContext CreateCopy() => this;
	}

	#endregion
}
