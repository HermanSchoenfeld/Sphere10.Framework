// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;


namespace Sphere10.Framework.Windows;

public sealed class WindowsMouseHook : BaseMouseHook, IComponent {
	public new event EventHandler Disposed;
	public static readonly TimeSpan DefaultMovingStoppedInterval;
	private IntPtr _hMouseHook;
	private WinAPI.USER32.HookProc _mouseHookProcedure;
	private readonly SerialThreadPool _mouseActivityQueue = new(error => SystemLog.Exception(error));
	// Guarded by the base's lock, as the hook's lifecycle is.
	private long _activityGeneration;

	static WindowsMouseHook() => DefaultMovingStoppedInterval = TimeSpan.FromMilliseconds(100);

	public WindowsMouseHook()
		: this(new PollDrivenActiveApplicationMonitor()) {
	}

	public WindowsMouseHook(TimeSpan movingStoppedInterval)
		: this(new PollDrivenActiveApplicationMonitor(), movingStoppedInterval) {
	}

	public WindowsMouseHook(IActiveApplicationMonitor activeApplicationMonitor)
		: this(activeApplicationMonitor, DefaultMovingStoppedInterval) {
	}

	public WindowsMouseHook(IActiveApplicationMonitor activeApplicationMonitor, TimeSpan movingStoppedInterval)
		: base(activeApplicationMonitor, movingStoppedInterval) {
		_hMouseHook = IntPtr.Zero;
	}

	public override void InstallHook() {
		if (Status != DeviceHookStatus.Uninstalled && !Disposing) {
			throw new SoftwareException("Mouse hook has already been installed. Current Status is '{0}'", Status);
		}

		if (_hMouseHook == IntPtr.Zero) {
			using (Process process = Process.GetCurrentProcess()) {
				// Keep the delegate as a field to prevent garbage collection
				_mouseHookProcedure = new WinAPI.USER32.HookProc(MouseHookProc);
				_hMouseHook = WinAPI.USER32.SetWindowsHookEx(
					WinAPI.USER32.HookType.WH_MOUSE_LL,
					_mouseHookProcedure,
					//Marshal.GetHINSTANCE(Assembly.GetExecutingAssembly().GetModules()[0])   // NOTE: 2021-08-03 removed since .NET 4+ and Core 3+ use new approach https://www.programmersought.com/article/51595908521/
					WinAPI.KERNEL32.GetModuleHandle(null),
					0
				);

				if (_hMouseHook == IntPtr.Zero && !Disposing) {
					throw new WindowsException(WinAPI.KERNEL32.GetLastError(), "Windows did not allow the application to install a mouse hook.");
				}
			}
		}
		Status = DeviceHookStatus.Disabled;
	}

	public override void UninstallHook() {
		AdvanceActivityGeneration();
		if (Status == DeviceHookStatus.Uninstalled && !Disposing) {
			throw new SoftwareException("Mouse hook has not installed. Current Status is '{0}'", Status);
		}
		if (_hMouseHook != IntPtr.Zero) {
			if (!WinAPI.USER32.UnhookWindowsHookEx(_hMouseHook) && !Disposing) {
				throw new WindowsException(WinAPI.KERNEL32.GetLastError(), "Windows did not allow the application to uninstall mouse hook.");
			}
		}
		_hMouseHook = IntPtr.Zero;
		_mouseHookProcedure = null;
		Status = DeviceHookStatus.Uninstalled;
	}

	public override void StartHook() {
		AdvanceActivityGeneration();
		base.StartHook();
	}

	public override void StopHook() {
		AdvanceActivityGeneration();
		base.StopHook();
	}


	public override void Simulate(MouseButton button, MouseButtonState buttonState, int screenX, int screenY)
		=> HooksTool.SimulateMouseDeviceAction(button, buttonState, screenX, screenY);

	private IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam) {
		var mouseMessages = (WinAPI.USER32.WM)wParam;
		var intercept = false;
		if (Status == DeviceHookStatus.Active) {
			var arrivalTimestamp = Environment.TickCount64;
			var oldPriority = Thread.CurrentThread.Priority;
			try {
				Thread.CurrentThread.Priority = ThreadPriority.Highest;

				// Fetch the low-level struct
				var mouseHookStruct = (WinAPI.USER32.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(WinAPI.USER32.MSLLHOOKSTRUCT));

				// Determine button that was clicked
				if (nCode >= 0) {
					var clickType = MouseClickType.None;
					var buttonClicked = MouseButton.None;
					var buttonState = MouseButtonState.None;
					int wheelDelta = 0;

					if ((mouseMessages & WinAPI.USER32.WM.MOUSEWHEEL) == WinAPI.USER32.WM.MOUSEWHEEL) {
						wheelDelta = Tools.Windows.Win32.GET_WHEEL_DELTA_WPARAM(mouseHookStruct.mouseData) * WinAPI.USER32.WHEEL_DELTA;
					} else {
						if ((mouseMessages & WinAPI.USER32.WM.LBUTTONDOWN) == WinAPI.USER32.WM.LBUTTONDOWN) {
							buttonClicked = MouseButton.Left;
							buttonState = MouseButtonState.Down;
							clickType = (mouseMessages & WinAPI.USER32.WM.LBUTTONDBLCLK) == WinAPI.USER32.WM.LBUTTONDBLCLK ? MouseClickType.Double : MouseClickType.Single;
						}

						if ((mouseMessages & WinAPI.USER32.WM.LBUTTONUP) == WinAPI.USER32.WM.LBUTTONUP) {
							buttonClicked = MouseButton.Left;
							buttonState = MouseButtonState.Up;
							clickType = (mouseMessages & WinAPI.USER32.WM.LBUTTONDBLCLK) == WinAPI.USER32.WM.LBUTTONDBLCLK ? MouseClickType.Double : MouseClickType.Single;
						}

						if ((mouseMessages & WinAPI.USER32.WM.RBUTTONDOWN) == WinAPI.USER32.WM.RBUTTONDOWN) {
							buttonClicked = MouseButton.Right;
							buttonState = MouseButtonState.Down;
							clickType = (mouseMessages & WinAPI.USER32.WM.RBUTTONDBLCLK) == WinAPI.USER32.WM.RBUTTONDBLCLK ? MouseClickType.Double : MouseClickType.Single;
						}

						if ((mouseMessages & WinAPI.USER32.WM.RBUTTONUP) == WinAPI.USER32.WM.RBUTTONUP) {
							buttonClicked = MouseButton.Right;
							buttonState = MouseButtonState.Up;
							clickType = (mouseMessages & WinAPI.USER32.WM.RBUTTONDBLCLK) == WinAPI.USER32.WM.RBUTTONDBLCLK ? MouseClickType.Double : MouseClickType.Single;
						}


						if ((mouseMessages & WinAPI.USER32.WM.MBUTTONDOWN) == WinAPI.USER32.WM.MBUTTONDOWN) {
							buttonClicked = MouseButton.Middle;
							buttonState = MouseButtonState.Down;
							clickType = (mouseMessages & WinAPI.USER32.WM.MBUTTONDBLCLK) == WinAPI.USER32.WM.MBUTTONDBLCLK ? MouseClickType.Double : MouseClickType.Single;
						}
						if ((mouseMessages & WinAPI.USER32.WM.MBUTTONUP) == WinAPI.USER32.WM.MBUTTONUP) {
							buttonClicked = MouseButton.Middle;
							buttonState = MouseButtonState.Up;
							clickType = (mouseMessages & WinAPI.USER32.WM.MBUTTONDBLCLK) == WinAPI.USER32.WM.MBUTTONDBLCLK ? MouseClickType.Double : MouseClickType.Single;
						}

						if ((mouseMessages & WinAPI.USER32.WM.XBUTTONDOWN) == WinAPI.USER32.WM.XBUTTONDOWN) {
							buttonClicked = (Tools.Windows.Win32.HIWORD(mouseHookStruct.mouseData) & (ushort)WinAPI.USER32.MouseEventDataXButtons.XBUTTON1) == (ushort)WinAPI.USER32.MouseEventDataXButtons.XBUTTON1
								? MouseButton.XButton1
								: MouseButton.XButton2;
							buttonState = MouseButtonState.Down;
							clickType = (mouseMessages & WinAPI.USER32.WM.XBUTTONDBLCLK) == WinAPI.USER32.WM.XBUTTONDBLCLK ? MouseClickType.Double : MouseClickType.Single;
						}

						if ((mouseMessages & WinAPI.USER32.WM.XBUTTONUP) == WinAPI.USER32.WM.XBUTTONUP) {
							buttonClicked = (Tools.Windows.Win32.HIWORD(mouseHookStruct.mouseData) & (ushort)WinAPI.USER32.MouseEventDataXButtons.XBUTTON2) == (ushort)WinAPI.USER32.MouseEventDataXButtons.XBUTTON2
								? MouseButton.XButton1
								: MouseButton.XButton2;
							buttonState = MouseButtonState.Up;
							clickType = (mouseMessages & WinAPI.USER32.WM.XBUTTONDBLCLK) == WinAPI.USER32.WM.XBUTTONDBLCLK ? MouseClickType.Double : MouseClickType.Single;
						}

					}

					intercept = ShouldIntercept?.Invoke(buttonClicked, buttonState) ?? false;

					// Independent workers can turn forward motion into an apparent reversal; preserve native arrival order.
					// Each event reads the generation once here and once where it is processed, each under a brief read scope.
					var generation = ActivityGeneration;
					void ProcessActivity() {
						if (Status == DeviceHookStatus.Active && !Disposing && generation == ActivityGeneration)
							base.ProcessMouseActivity(mouseHookStruct.pt.x, mouseHookStruct.pt.y, buttonClicked, buttonState, clickType, wheelDelta, arrivalTimestamp);
					}
					if (ProcessAsyncronously)
						_mouseActivityQueue.QueueUserWorkItem(ProcessActivity);
					else
						ProcessActivity();
				}
			} finally {
				Thread.CurrentThread.Priority = oldPriority;
			}
		}

		return intercept ? new IntPtr(1) : WinAPI.USER32.CallNextHookEx(_hMouseHook, nCode, wParam, lParam);
	}


	public override void Dispose() {
		if (base.Disposed)
			return;
		base.Dispose();
		Disposed?.Invoke(this, EventArgs.Empty);
	}

	public ISite Site { get; set; }

	// The generation of the hook's activity. An event processed under another generation than it arrived in is dropped.
	private long ActivityGeneration {
		get {
			using (_syncObject.EnterReadScope())
				return _activityGeneration;
		}
	}

	// Retires the events already queued, so that a stopped, restarted or uninstalled hook does not process them.
	private void AdvanceActivityGeneration() {
		using (_syncObject.EnterWriteScope())
			_activityGeneration++;
	}

}

