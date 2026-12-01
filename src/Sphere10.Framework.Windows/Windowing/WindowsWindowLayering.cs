// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Windows;

/// <summary>
/// Answers z-order questions about top-level windows, and puts passive overlays back above windows that were placed over
/// them, without activating anything.
/// </summary>
public static class WindowsWindowLayering {

	/// <summary>Returns the visible click-through layered windows that sit above every one of the reference windows.</summary>
	/// <remarks>
	/// Enumeration walks the z-order from the top and stops at the first reference window, so an overlay between two
	/// reference windows is not reported. Callers that capture the desktop use this to exclude overlays that remain
	/// visible live above their capture surface, without hiding overlays that the surface already covers.
	/// </remarks>
	public static IntPtr[] GetPassiveOverlaysAbove(IntPtr[] referenceWindows) {
		var references = new HashSet<IntPtr>(referenceWindows ?? Array.Empty<IntPtr>());
		references.Remove(IntPtr.Zero);
		if (references.Count == 0)
			return Array.Empty<IntPtr>();
		var overlays = new List<IntPtr>();
		WinAPI.USER32.EnumWindows((window, _) => {
			if (references.Contains(window))
				return false;
			if (WinAPI.USER32.IsWindowVisible(window) && !WinAPI.USER32.IsIconic(window) && IsPassiveOverlay(window))
				overlays.Add(window);
			return true;
		}, IntPtr.Zero);
		return overlays.ToArray();
	}

	/// <summary>Returns the visible click-through layered windows of the topmost band, from the top down.</summary>
	/// <remarks>A window newly placed at the top of that band lands above every one of them.</remarks>
	public static IntPtr[] GetTopmostPassiveOverlays() {
		// Windows are enumerated from the top down, and the topmost band comes first in the z-order.
		var overlays = new List<IntPtr>();
		WinAPI.USER32.EnumWindows((window, _) => {
			if (!IsTopmost(window))
				return false;
			if (WinAPI.USER32.IsWindowVisible(window) && !WinAPI.USER32.IsIconic(window) && IsPassiveOverlay(window))
				overlays.Add(window);
			return true;
		}, IntPtr.Zero);
		return overlays.ToArray();
	}

	/// <summary>Puts the given overlays back above the reference windows, keeping the order given (highest first), and returns how many it moved.</summary>
	/// <remarks>
	/// Placing a window in the topmost band puts it above the overlays that were over it. A caller that places its capture
	/// surface again reads the overlays above it first and restores them afterwards. Nothing is moved while every overlay
	/// is still above the reference windows. An overlay that has closed, is hidden, or belongs to a process whose windows
	/// this process may not move is left as it is.
	/// </remarks>
	public static int RestoreAbove(IntPtr[] overlays, IntPtr[] referenceWindows) {
		// Nothing is moved while every overlay that is still shown is above the reference windows.
		Guard.ArgumentNotNull(overlays, nameof(overlays));
		if (overlays.Length == 0)
			return 0;
		var above = new HashSet<IntPtr>(GetPassiveOverlaysAbove(referenceWindows));
		if (Array.TrueForAll(overlays, overlay => above.Contains(overlay) || !IsShown(overlay)))
			return 0;

		// The lowest goes first, so that each later one lands above it. Each overlay stays in the band it is in.
		const WinAPI.USER32.SetWindowPosFlags keepPlaceAndFocus
			= WinAPI.USER32.SetWindowPosFlags.SWP_NOMOVE | WinAPI.USER32.SetWindowPosFlags.SWP_NOSIZE | WinAPI.USER32.SetWindowPosFlags.SWP_NOACTIVATE;
		var moved = 0;
		for (var index = overlays.Length - 1; index >= 0; index--) {
			var overlay = overlays[index];
			if (!IsShown(overlay))
				continue;
			if (WinAPI.USER32.SetWindowPos(overlay, IsTopmost(overlay) ? WinAPI.USER32.HWND_TOPMOST : WinAPI.USER32.HWND_TOP, 0, 0, 0, 0, keepPlaceAndFocus))
				moved++;
		}
		return moved;
	}

	/// <summary>Whether the window is a layered, click-through surface such as a pointer sprite or screen annotation overlay.</summary>
	public static bool IsPassiveOverlay(IntPtr window) {
		var extendedStyle = unchecked((uint)WinAPI.USER32.GetWindowLong(window, WinAPI.USER32.GWL_EXSTYLE).ToInt64());
		return (extendedStyle & WinAPI.USER32.WS_EX_LAYERED) != 0 && (extendedStyle & WinAPI.USER32.WS_EX_TRANSPARENT) != 0;
	}

	// Whether the window is in the topmost band.
	private static bool IsTopmost(IntPtr window)
		=> (unchecked((uint)WinAPI.USER32.GetWindowLong(window, WinAPI.USER32.GWL_EXSTYLE).ToInt64()) & WinAPI.USER32.WS_EX_TOPMOST) != 0;

	// Whether the handle is still a window that is visible and not minimized.
	private static bool IsShown(IntPtr window) => WinAPI.USER32.IsWindow(window) && WinAPI.USER32.IsWindowVisible(window) && !WinAPI.USER32.IsIconic(window);
}
