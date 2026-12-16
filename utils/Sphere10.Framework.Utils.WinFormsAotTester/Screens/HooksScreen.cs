// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using Sphere10.Framework.Windows;
using Sphere10.Framework.Windows.Forms;

namespace Sphere10.Framework.Utils.WinFormsTester;

/// <summary>Explicitly starts and stops owned keyboard/mouse observation with bounded native output.</summary>
public partial class HooksScreen : ApplicationScreen {
	private readonly WindowsKeyboardHook _keyHook;
	private readonly WindowsMouseHook _mouseHook;
	private readonly System.Windows.Forms.Timer _refreshTimer;
	// Hook callbacks run on the hook's thread, so whether they are accepted, their counts and their pending text are guarded by this scope.
	private readonly SynchronizedObject _activityScope = new();
	private readonly Queue<string> _pendingText = new();
	private bool _acceptHookEvents;
	private ActivityCounts _counts;
	private bool _loaded;
	private bool _monitorRequested;
	private bool _hooksDisposed;

	/// <summary>Creates the demonstration without installing global input hooks.</summary>
	public HooksScreen() {
		InitializeComponent();
		Disposables.Add(_heading.Font);
		_refreshTimer = new System.Windows.Forms.Timer { Interval = 50 };
		_refreshTimer.Tick += RefreshTimer_Tick;
		_keyHook = new WindowsKeyboardHook();
		_keyHook.KeyActivity += _keyHook_KeyActivity;
		_keyHook.KeyDown += _keyHook_KeyDown;
		_keyHook.KeyUp += _keyHook_KeyUp;
		_mouseHook = new WindowsMouseHook();
		_mouseHook.Activity += _mouseHook_Activity;
		_mouseHook.Motion += _mouseHook_Motion;
		_mouseHook.MotionStart += _mouseHook_MotionStart;
		_mouseHook.MotionStop += _mouseHook_MotionStop;
		_mouseHook.Click += _mouseHook_Click;
		_mouseHook.Scroll += _mouseHook_Scroll;
		RefreshUI();
	}

	/// <summary>Creates the native counters without installing a global hook.</summary>
	protected override void OnLoad(EventArgs Event) {
		base.OnLoad(Event);
		_loaded = true;
		_status.Text = "Monitoring is off. Start explicitly to observe keyboard and mouse activity.";
	}

	protected override void OnHandleCreated(EventArgs Event) {
		base.OnHandleCreated(Event);
		StartHooks();
	}

	protected override void OnHandleDestroyed(EventArgs Event) {
		StopHooks();
		base.OnHandleDestroyed(Event);
	}

	protected override void OnDestroyScreen() {
		DisposeHooks();
		base.OnDestroyScreen();
	}

	private bool AcceptHookEvents {
		get {
			using (_activityScope.EnterReadScope())
				return _acceptHookEvents;
		}
		set {
			using (_activityScope.EnterWriteScope())
				_acceptHookEvents = value;
		}
	}

	private void StartHooks() {
		if (AcceptHookEvents || !_monitorRequested || !_loaded || _hooksDisposed || Disposing || IsDisposed || !IsHandleCreated || DesignMode)
			return;

		var started = false;
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => {
			if (!started)
				StopHooks();
		});
		_keyHook.StartHook();
		_mouseHook.StartHook();
		AcceptHookEvents = true;
		_refreshTimer.Start();
		started = true;
	}

	private void StopHooks() {
		AcceptHookEvents = false;
		_refreshTimer?.Stop();
		using var stopMouse = Tools.Scope.ExecuteOnDispose(() => StopHook(_mouseHook));
		StopHook(_keyHook);
	}

	private static void StopHook(IDeviceHook hook) {
		if (hook == null || hook.Status == DeviceHookStatus.Uninstalled)
			return;

		hook.StopHook();
		hook.UninstallHook();
	}

	private void DisposeHooks() {
		if (_hooksDisposed)
			return;

		_hooksDisposed = true;
		using (_activityScope.EnterWriteScope()) {
			_acceptHookEvents = false;
			_pendingText.Clear();
		}
		_refreshTimer.Stop();
		_refreshTimer.Tick -= RefreshTimer_Tick;
		_refreshTimer.Dispose();
		_keyHook.KeyActivity -= _keyHook_KeyActivity;
		_keyHook.KeyDown -= _keyHook_KeyDown;
		_keyHook.KeyUp -= _keyHook_KeyUp;
		_mouseHook.Activity -= _mouseHook_Activity;
		_mouseHook.Motion -= _mouseHook_Motion;
		_mouseHook.MotionStart -= _mouseHook_MotionStart;
		_mouseHook.MotionStop -= _mouseHook_MotionStop;
		_mouseHook.Click -= _mouseHook_Click;
		_mouseHook.Scroll -= _mouseHook_Scroll;
		using var disposeMouse = Tools.Scope.ExecuteOnDispose(_mouseHook.Dispose);
		_keyHook.Dispose();
	}

	private void _mouseHook_Scroll(object sender, MouseWheelEvent hookEvent) {
		using (_activityScope.EnterWriteScope()) {
			if (!_acceptHookEvents)
				return;

			_counts.MouseWheel++;
			QueueText($"Wheel Delta = {hookEvent.Delta}{Environment.NewLine}");
		}
	}

	private void _mouseHook_Click(object sender, MouseClickEvent hookEvent) {
		using (_activityScope.EnterWriteScope()) {
			if (!_acceptHookEvents)
				return;

			switch (hookEvent.ButtonState) {
				case MouseButtonState.Down:
					_counts.MouseClickDown++;
					break;
				case MouseButtonState.Up:
					_counts.MouseClickUp++;
					break;
			}
			QueueText($"Clicked {hookEvent.Buttons} {hookEvent.ButtonState} ({hookEvent.ClickType}){Environment.NewLine}");
		}
	}

	private void _mouseHook_Activity(object sender, MouseEvent hookEvent) {
		using (_activityScope.EnterWriteScope())
			if (_acceptHookEvents)
				_counts.MouseActivity++;
	}

	private void _mouseHook_MotionStop(object sender, MouseMoveEvent hookEvent) {
		using (_activityScope.EnterWriteScope())
			if (_acceptHookEvents)
				_counts.MouseMotionStop++;
	}

	private void _mouseHook_MotionStart(object sender, MouseMoveEvent hookEvent) {
		using (_activityScope.EnterWriteScope())
			if (_acceptHookEvents)
				_counts.MouseMotionStart++;
	}

	private void _mouseHook_Motion(object sender, MouseMoveEvent hookEvent) {
		using (_activityScope.EnterWriteScope())
			if (_acceptHookEvents)
				_counts.MouseMotion++;
	}

	private void _keyHook_KeyUp(object sender, KeyEvent hookEvent) {
		using (_activityScope.EnterWriteScope()) {
			if (!_acceptHookEvents)
				return;

			_counts.KeyUp++;
			QueueText($"Key Up = {hookEvent.Key}{Environment.NewLine}");
		}
	}

	private void _keyHook_KeyDown(object sender, KeyEvent hookEvent) {
		using (_activityScope.EnterWriteScope()) {
			if (!_acceptHookEvents)
				return;

			_counts.KeyDown++;
			QueueText($"Key Down = {hookEvent.Key}{Environment.NewLine}");
		}
	}

	private void _keyHook_KeyActivity(object sender, KeyEvent hookEvent) {
		using (_activityScope.EnterWriteScope())
			if (_acceptHookEvents)
				_counts.KeyActivity++;
	}

	private void RefreshTimer_Tick(object sender, EventArgs hookEvent) {
		if (!AcceptHookEvents || Disposing || IsDisposed || !IsHandleCreated)
			return;

		RefreshUI();
	}

	private void RefreshUI() {
		// Hook callbacks only collect data; the UI timer takes it under the scope and owns all control updates.
		var output = new StringBuilder();
		ActivityCounts counts;
		using (_activityScope.EnterWriteScope()) {
			while (_pendingText.TryDequeue(out var line))
				output.Append(line);
			counts = _counts;
		}
		if (output.Length > 0) {
			textBox1.AppendText(output.ToString());
			if (textBox1.TextLength > 16000)
				textBox1.Text = textBox1.Text[^12000..];
		}

		_keyActivityEventsLabel.Text = counts.KeyActivity.ToString();
		_keyDownEventsLabel.Text = counts.KeyDown.ToString();
		_keyUpEventsLabel.Text = counts.KeyUp.ToString();
		_mouseActivityEventsLabel.Text = counts.MouseActivity.ToString();
		_mouseMoveEventsLabel.Text = counts.MouseMotion.ToString();
		_mouseStartEventsLabel.Text = counts.MouseMotionStart.ToString();
		_mouseStopEventsLabel.Text = counts.MouseMotionStop.ToString();
		_clickDownEventsLabel.Text = counts.MouseClickDown.ToString();
		_clickUpEventLabel.Text = counts.MouseClickUp.ToString();
		_wheelEvents.Text = counts.MouseWheel.ToString();
	}

	// The user starts observation deliberately; construction and screen activation stay resource-free.
	private void StartClicked(object sender, EventArgs e) {
		try {
			_monitorRequested = true;
			StartHooks();
			_status.Text = "Monitoring keyboard and mouse events. Stop ends global observation.";
		} catch (Exception error) {
			_monitorRequested = false;
			StopHooks();
			_status.Text = "Could not start monitoring: " + error.Message;
		}
	}

	private void StopClicked(object sender, EventArgs e) {
		_monitorRequested = false;
		StopHooks();
		_status.Text = "Monitoring stopped. Recorded counters remain available.";
	}

	private void ClearClicked(object sender, EventArgs e) {
		using (_activityScope.EnterWriteScope()) {
			_pendingText.Clear();
			_counts = default;
		}
		textBox1.Clear();
		RefreshUI();
	}

	// Bound callback backlog even when the UI is temporarily busy. Runs under the activity scope.
	private void QueueText(string text) {
		if (_pendingText.Count < 2000)
			_pendingText.Enqueue(text);
	}

	#region Inner Types

	/// <summary>The number of each hook event observed since the last clear.</summary>
	private struct ActivityCounts {
		public long KeyActivity;
		public long KeyDown;
		public long KeyUp;
		public long MouseActivity;
		public long MouseMotion;
		public long MouseMotionStart;
		public long MouseMotionStop;
		public long MouseClickDown;
		public long MouseClickUp;
		public long MouseWheel;
	}

	#endregion
}
