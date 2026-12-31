// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Sphere10.Framework.Windows;

/// <summary>
/// Attaches this process to the console of a command shell, so that a windowed program started from a command prompt can write to it, and releases the
/// console on disposal.
/// </summary>
/// <remarks>
/// <para>The scope is attached only when the shell's console could be attached. It is not when there is no shell, when the shell has no console, or
/// when this process already has a console. <see cref="IsAttached"/> tells which, and nothing is thrown.</para>
/// <para>On attaching, the prompt the shell has already drawn is cleared so that output starts on its line. This is done on the console's own
/// screen buffer, so it does not depend on the standard output of this process, which a caller may have redirected to a file or a pipe. A console
/// whose screen buffer cannot be opened stays attached with its prompt as it was.</para>
/// <para>Disposal releases the console and sends Enter to the shell's window, which draws a new prompt.</para>
/// </remarks>
public readonly struct AttachToCommandPromptScope : IScope {

	/// <summary>Attaches to the console of the foreground window when that window belongs to <c>cmd</c> or Windows PowerShell.</summary>
	public AttachToCommandPromptScope()
		: this(FindForegroundShell()) {
	}

	/// <summary>Attaches to the console of <paramref name="shell"/>. A null shell gives an unattached scope.</summary>
	public AttachToCommandPromptScope(Process shell) {
		// Without a shell, or with a console that cannot be attached, the scope stays unattached
		if (shell is null || !WinAPI.KERNEL32.AttachConsole(shell.Id))
			return;
		ClearPromptLine();
		IsAttached = true;
		Shell = shell;
	}

	/// <summary>Whether this scope attached the process to the shell's console.</summary>
	public bool IsAttached { get; }

	/// <summary>The shell whose console is attached, or null when the scope is not attached.</summary>
	public Process Shell { get; }

	/// <summary>Releases the console and has the shell draw a new prompt. An unattached scope does nothing.</summary>
	public void Dispose() {
		if (!IsAttached)
			return;
		WinAPI.KERNEL32.FreeConsole();

		// A shell without a window has no prompt to draw, and a message without a window would go to this thread
		var shellWindow = Shell.MainWindowHandle;
		if (shellWindow != IntPtr.Zero)
			WinAPI.USER32.PostMessage(shellWindow, (int)WinAPI.USER32.WM.KEYDOWN, (int)VirtualKey.Return, 0);
	}

	/// <summary>Disposes at once in the calling thread, as <see cref="Dispose"/> does, and returns a completed task.</summary>
	public ValueTask DisposeAsync() {
		Dispose();
		return ValueTask.CompletedTask;
	}

	private static Process FindForegroundShell() {
		// Only a command shell in the foreground is one this process was started from
		var foregroundWindowHWND = WinAPI.USER32.GetForegroundWindow();
		WinAPI.USER32.GetWindowThreadProcessId(foregroundWindowHWND, out var shellProcessID);
		var shell = Process.GetProcessById((int)shellProcessID);
		return shell.ProcessName.ToUpperInvariant().IsIn("CMD", "POWERSHELL", "POWERSHELL_ISE") ? shell : null;
	}

	private static void ClearPromptLine() {
		// The attached console's screen buffer is opened by name, because the standard output of this process may be redirected or absent
		using var screen = WinAPI.KERNEL32.CreateFile("CONOUT$", WinAPI.KERNEL32.GENERIC_READ | WinAPI.KERNEL32.GENERIC_WRITE, FileShare.ReadWrite,
			IntPtr.Zero, FileMode.Open, 0U, IntPtr.Zero);
		if (screen.IsInvalid || !WinAPI.KERNEL32.GetConsoleScreenBufferInfo(screen, out var info))
			return;

		// The prompt is blanked up to the cursor, which then goes to the start of the line above, as the shell's next prompt follows a line break
		var cursor = info.dwCursorPosition;
		WinAPI.KERNEL32.FillConsoleOutputCharacterW(screen, ' ', (uint)cursor.X, new WinAPI.KERNEL32.COORD { X = 0, Y = cursor.Y }, out _);
		WinAPI.KERNEL32.SetConsoleCursorPosition(screen, new WinAPI.KERNEL32.COORD { X = 0, Y = (short)Math.Max(0, cursor.Y - 1) });
	}
}
