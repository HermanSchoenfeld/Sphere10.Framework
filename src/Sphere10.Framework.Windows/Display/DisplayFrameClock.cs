// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace Sphere10.Framework.Windows;

/// <summary>Raises <see cref="Frame"/> on a synchronization context once per desktop composition frame, or less often when throttled.</summary>
/// <remarks>
/// A background thread waits on a high-resolution waitable timer whose period follows the compositor's refresh rate, which it
/// re-reads every second so rate changes are followed. A frame still queued on the context is never queued twice, so a slow
/// handler lowers the rate instead of building a backlog. Use it for work that must keep pace with the screen, such as
/// re-rendering magnifier windows, where a WinForms timer's 15.6 millisecond granularity or a fixed interval would lag.
/// Start, stop and dispose the clock on the thread that owns the context. The worker, the context and other readers share the
/// rate, the interval, the frame count and the pending frame under one lock, which each frame takes briefly.
/// </remarks>
public sealed class DisplayFrameClock : SyncDisposable {
	public event EventHandlerEx Frame;

	private const double FallbackRefreshRate = 60.0;
	private const double MinimumRefreshRate = 24.0;
	private const double MaximumRefreshRate = 500.0;
	private static readonly TimeSpan RateReadInterval = TimeSpan.FromSeconds(1);

	private readonly SynchronizationContext _context;
	private readonly SendOrPostCallback _raiseFrame;
	private readonly SynchronizedObject _lock = new();
	private TimeSpan _minimumInterval;
	private double _refreshRate = FallbackRefreshRate;
	private long _frameCount;
	private int _generation;
	private bool _pending;
	private bool _disposed;

	public DisplayFrameClock()
		: this(SynchronizationContext.Current ?? throw new InvalidOperationException("Create the clock on a thread with a synchronization context, or pass one.")) {
	}

	public DisplayFrameClock(SynchronizationContext context) {
		Guard.ArgumentNotNull(context, nameof(context));
		_context = context;
		_raiseFrame = RaiseFrame;
		ReadRefreshRate();
	}

	public bool IsRunning { get; private set; }

	/// <summary>The compositor's refresh rate, in frames per second, as last read; 60 when Windows does not report one.</summary>
	public double RefreshRate {
		get {
			using (_lock.EnterReadScope())
				return _refreshRate;
		}
	}

	/// <summary>The shortest time between frames; zero (the default) follows every composition frame.</summary>
	public TimeSpan MinimumInterval {
		get {
			using (_lock.EnterReadScope())
				return _minimumInterval;
		}
		set {
			Guard.Argument(value >= TimeSpan.Zero, nameof(value), "The minimum interval cannot be negative.");
			using (_lock.EnterWriteScope())
				_minimumInterval = value;
		}
	}

	/// <summary>The number of frames raised since the clock was created.</summary>
	public long FrameCount {
		get {
			using (_lock.EnterReadScope())
				return _frameCount;
		}
	}

	/// <summary>Starts a worker of a new generation, which raises frames until the clock is stopped or disposed.</summary>
	public void Start() {
		// A running clock keeps its worker
		ObjectDisposedException.ThrowIf(_disposed, this);
		if (IsRunning)
			return;
		IsRunning = true;
		int generation;
		using (_lock.EnterWriteScope())
			generation = ++_generation;
		new Thread(Run) { IsBackground = true, Name = "Display frame clock", Priority = ThreadPriority.AboveNormal }.Start(generation);
	}

	/// <summary>Stops raising frames; a frame already queued is discarded. The worker ends after its current wait.</summary>
	public void Stop() {
		// A new generation retires the worker and the frame it may have queued
		if (!IsRunning)
			return;
		IsRunning = false;
		using (_lock.EnterWriteScope())
			_generation++;
	}

	protected override void DisposeInternal() {
		if (_disposed)
			return;
		Stop();
		_disposed = true;
	}

	// Waits out each frame and queues it on the context, until the worker's generation has passed. Each frame takes the lock twice, briefly.
	private void Run(object state) {
		var generation = (int)state;
		using var timer = CreateTimer();
		var sinceRateRead = Stopwatch.StartNew();
		while (true) {
			// Follow rate changes, and take the frame interval while the generation is still current
			if (sinceRateRead.Elapsed >= RateReadInterval) {
				ReadRefreshRate();
				sinceRateRead.Restart();
			}
			TimeSpan interval;
			using (_lock.EnterReadScope()) {
				if (_generation != generation)
					return;
				interval = TimeSpan.FromSeconds(1.0 / _refreshRate);
				if (_minimumInterval > interval)
					interval = _minimumInterval;
			}
			Wait(timer, interval);

			// A frame still pending on the context is not queued again, and the frame is posted outside the lock
			using (_lock.EnterWriteScope()) {
				if (_generation != generation)
					return;
				if (_pending)
					continue;
				_pending = true;
			}
			if (!TryPost(generation))
				return;
		}
	}

	// The owner may tear its context down (a closing WinForms application) while a stopped worker finishes its last wait.
	private bool TryPost(int generation) {
		try {
			_context.Post(_raiseFrame, generation);
			return true;
		} catch (Exception error) when (error is InvalidOperationException || error is ObjectDisposedException) {
			using (_lock.EnterWriteScope())
				_pending = false;
			return false;
		}
	}

	// The frame stays pending until its handler returns, so a handler slower than a frame never finds the next frame already
	// queued: WinForms drains marshaled callbacks in one loop, and a constant supply would starve input and painting.
	private void RaiseFrame(object state) {
		try {
			// A frame of a stopped or restarted clock is dropped, and handlers run outside the lock
			using (_lock.EnterWriteScope()) {
				if (_generation != (int)state)
					return;
				_frameCount++;
			}
			NotifyFrame();
		} finally {
			using (_lock.EnterWriteScope())
				_pending = false;
		}
	}

	private void NotifyFrame() => Frame?.Invoke();

	private void ReadRefreshRate() {
		var info = new WinAPI.DWMAPI.DWM_TIMING_INFO { cbSize = (uint)Marshal.SizeOf<WinAPI.DWMAPI.DWM_TIMING_INFO>() };
		var rate = FallbackRefreshRate;
		if (WinAPI.DWMAPI.DwmGetCompositionTimingInfo(IntPtr.Zero, ref info) == 0 && info.rateRefresh.uiDenominator != 0)
			rate = ((double)info.rateRefresh.uiNumerator / info.rateRefresh.uiDenominator).ClipTo(MinimumRefreshRate, MaximumRefreshRate);
		using (_lock.EnterWriteScope())
			_refreshRate = rate;
	}

	// A high-resolution timer is not bound to the 15.6 ms system tick; older Windows falls back to an ordinary timer, then to sleeping.
	private static WinAPI.KERNEL32.KernelHandle CreateTimer() {
		var timer = WinAPI.KERNEL32.CreateWaitableTimerExW(IntPtr.Zero, null, WinAPI.KERNEL32.CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, WinAPI.KERNEL32.TIMER_ALL_ACCESS);
		if (!timer.IsInvalid)
			return timer;
		timer.Dispose();
		timer = WinAPI.KERNEL32.CreateWaitableTimerExW(IntPtr.Zero, null, 0, WinAPI.KERNEL32.TIMER_ALL_ACCESS);
		if (!timer.IsInvalid)
			return timer;
		timer.Dispose();
		return null;
	}

	private static void Wait(WinAPI.KERNEL32.KernelHandle timer, TimeSpan interval) {
		if (timer != null) {
			var dueTime = -interval.Ticks;
			if (WinAPI.KERNEL32.SetWaitableTimer(timer, ref dueTime, 0, IntPtr.Zero, IntPtr.Zero, false)) {
				WinAPI.KERNEL32.WaitForSingleObject(timer, (uint)Math.Ceiling(interval.TotalMilliseconds) + 250);
				return;
			}
		}
		Thread.Sleep(interval);
	}
}
