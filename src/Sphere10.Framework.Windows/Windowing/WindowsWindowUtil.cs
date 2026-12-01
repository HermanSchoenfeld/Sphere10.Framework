// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Windows;
using Sphere10.Framework;

namespace Tools;

public static partial class Windows {

	/// <summary>Discovers the existing borrowed-window queries and verified message operations through Tools.Windows.Windowing.</summary>
	/// <remarks>Synchronous operations retain their worker-thread requirements. No window or native handle is retained by this utility.</remarks>
	public static class Windowing {
		/// <summary>Reads the window at a physical desktop point using the existing worker query.</summary>
		public static WindowsWindowTarget ReadAtPhysicalPoint(Point point, Action checkpoint = null)
			=> WindowsWindow.ReadAtPhysicalPoint(point, checkpoint);

		/// <summary>Reads the pointer and its window in physical desktop coordinates on a worker.</summary>
		public static WindowsWindowTarget ReadAtPointer(Action checkpoint = null) => WindowsWindow.ReadAtPointer(checkpoint);

		/// <summary>Enumerates top-level windows with optional captions, process details and early hidden/minimized filtering.</summary>
		/// <remarks>Omit titles when a worker may be joined by a UI thread; own-process caption reads otherwise send synchronous window messages.</remarks>
		public static WindowsWindowInfo[] Enumerate(bool includeProcessDetails, bool includeTitles, bool visibleOnly, Action checkpoint = null)
			=> WindowsWindow.Enumerate(includeProcessDetails, includeTitles, visibleOnly, checkpoint);

		/// <summary>Enumerates top-level windows synchronously on the calling worker.</summary>
		public static WindowsWindowInfo[] Enumerate(Action checkpoint = null) => WindowsWindow.Enumerate(checkpoint);

		/// <summary>Enumerates top-level windows synchronously with the chosen process-detail policy.</summary>
		public static WindowsWindowInfo[] Enumerate(bool includeProcessDetails, Action checkpoint = null) => WindowsWindow.Enumerate(includeProcessDetails, checkpoint);

		/// <summary>Enumerates the chosen window families synchronously on the calling worker.</summary>
		public static WindowsWindowInfo[] Enumerate(WindowsWindowEnumerationScope scope, bool includeProcessDetails = true, Action checkpoint = null)
			=> WindowsWindow.Enumerate(scope, includeProcessDetails, checkpoint);

		/// <summary>Reads a borrowed HWND synchronously without acquiring ownership of that window.</summary>
		public static bool TryGetInfo(IntPtr handle, out WindowsWindowInfo info) => WindowsWindow.TryGetInfo(handle, out info);

		/// <summary>Reads a borrowed HWND with the existing optional process-detail query.</summary>
		public static bool TryGetInfo(IntPtr handle, bool includeProcessDetails, out WindowsWindowInfo info) => WindowsWindow.TryGetInfo(handle, includeProcessDetails, out info);

		/// <summary>Verifies the captured owner and reads bounds in the calling worker's DPI context.</summary>
		public static Rectangle GetBounds(WindowsWindowInfo expected) => WindowsWindow.GetBounds(expected);

		/// <summary>Verifies the captured owner and reads outer bounds in physical desktop pixels.</summary>
		public static Rectangle GetPhysicalBounds(WindowsWindowInfo expected) => WindowsWindow.GetPhysicalBounds(expected);

		/// <summary>Reads verified physical visible-frame bounds with the existing outer-bound fallback.</summary>
		public static Rectangle GetVisiblePhysicalBounds(WindowsWindowInfo expected) => WindowsWindow.GetVisiblePhysicalBounds(expected);

		/// <summary>Verifies a picked window and resolves its top-level ancestor with physical visible-frame bounds on a worker.</summary>
		public static WindowsWindowTarget GetTopLevelTarget(WindowsWindowInfo expected, Action checkpoint = null)
			=> WindowsWindow.GetTopLevelTarget(expected, checkpoint);

		/// <summary>Reads the executable path after verifying the captured window owner on a worker.</summary>
		public static string GetExecutablePath(WindowsWindowInfo expected, Action checkpoint = null)
			=> WindowsWindow.GetExecutablePath(expected, checkpoint);

		/// <summary>Reads the executable path of the application a verified top-level window shows: a Store app's own rather than its frame host's.</summary>
		public static string GetApplicationExecutablePath(WindowsWindowInfo expected, Action checkpoint = null)
			=> WindowsWindow.GetApplicationExecutablePath(expected, checkpoint);

		/// <summary>Posts a message synchronously after the existing process and window identity checks.</summary>
		public static NativeWindowMessageResult Post(WindowsWindowInfo target, uint message, UIntPtr wParam, IntPtr lParam, Action checkpoint = null)
			=> WindowMessageSender.Post(target, message, wParam, lParam, checkpoint);

		/// <summary>Sends a message on the calling worker after the existing identity and timeout checks.</summary>
		public static NativeWindowMessageResult Send(WindowsWindowInfo target, uint message, UIntPtr wParam, IntPtr lParam,
			WinAPI.USER32.SendMessageTimeoutFlags flags, uint timeoutMilliseconds, Action checkpoint = null) {
			return WindowMessageSender.Send(target, message, wParam, lParam, flags, timeoutMilliseconds, checkpoint);
		}

		/// <summary>Dispatches to the verified process's main window through the existing message service.</summary>
		public static void SendMainWindowMessage(ProcessIdentity identity, uint message, UIntPtr wParam, IntPtr lParam, bool post = false,
			uint timeoutMilliseconds = 5000, Action checkpoint = null) {
			WindowMessageSender.SendMainWindowMessage(identity, message, wParam, lParam, post, timeoutMilliseconds, checkpoint);
		}

		/// <summary>Passes the calling process's foreground right to another process, such as a replacement it started.</summary>
		/// <remarks>Windows grants the right only while the caller may set the foreground itself (it owns the foreground or received
		/// the last input); returns false otherwise or when the process does not exist. The target still activates its own window.</remarks>
		public static bool AllowForeground(int processId) {
			Guard.ArgumentInRange(processId, 1, int.MaxValue, nameof(processId));
			return WinAPI.USER32.AllowSetForegroundWindow((uint)processId);
		}

		/// <summary>Starts a dedicated thread with a native message loop for windows, hooks and other objects that must not hold up the user-interface thread. The caller disposes it.</summary>
		public static WindowsMessageLoopThread CreateMessageLoopThread(string name) => new WindowsMessageLoopThread(name);
	}
}
