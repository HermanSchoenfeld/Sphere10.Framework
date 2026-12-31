// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Tests;

/// <summary>
/// Tests that <see cref="AttachToCommandPromptScope"/> attaches to a shell's console whatever the standard output of the attaching process is, and
/// stays unattached when the shell's console cannot be used.
/// </summary>
/// <remarks>
/// The test process lets go of its own console, as a windowed program has none, and takes its parent's console back afterwards. Its standard output
/// belongs to the test runner and is no console, which is the condition a program meets when its caller redirects its output.
/// </remarks>
[TestFixture]
[NonParallelizable]
public class AttachToCommandPromptScopeTests {
	private const int AttachParentProcess = -1;

	/// <summary>A process can attach to one console only, so the tests start without one.</summary>
	[SetUp]
	public void ReleaseOwnConsole() => WinAPI.KERNEL32.FreeConsole();

	/// <summary>The parent's console, when there is one, is taken back.</summary>
	[TearDown]
	public void RestoreOwnConsole() {
		WinAPI.KERNEL32.FreeConsole();
		WinAPI.KERNEL32.AttachConsole(AttachParentProcess);
	}

	/// <summary>A shell's console is attached, and released again, while the standard output of this process is no console.</summary>
	[Test]
	public async Task AttachesToAShellWhileStandardOutputIsNoConsole() {
		// A windowless command prompt that has answered owns a console
		using var shell = await StartWindowlessShellAsync();
		try {
			// Its cursor is put where a prompt of five characters on the fourth line would leave it
			Assert.That(WinAPI.KERNEL32.AttachConsole(shell.Id), Is.True);
			using (var screen = OpenConsoleScreen())
				Assert.That(WinAPI.KERNEL32.SetConsoleCursorPosition(screen, new WinAPI.KERNEL32.COORD { X = 5, Y = 3 }), Is.True);
			WinAPI.KERNEL32.FreeConsole();

			// The scope attaches without a fault, and its disposal releases the console
			var scope = default(AttachToCommandPromptScope);
			Assert.That(() => scope = new AttachToCommandPromptScope(shell), Throws.Nothing);
			Assert.That(scope.IsAttached, Is.True);
			Assert.That(scope.Shell, Is.SameAs(shell));
			Assert.That(scope.Dispose, Throws.Nothing);

			// A released console can be attached again, and the scope left its cursor at the start of the line above the prompt
			Assert.That(WinAPI.KERNEL32.AttachConsole(shell.Id), Is.True);
			using (var screen = OpenConsoleScreen()) {
				Assert.That(WinAPI.KERNEL32.GetConsoleScreenBufferInfo(screen, out var info), Is.True);
				Assert.That((info.dwCursorPosition.X, info.dwCursorPosition.Y), Is.EqualTo(((short)0, (short)2)));
			}
		} finally {
			shell.Kill();
		}
	}

	/// <summary>A process whose console cannot be attached leaves the scope unattached, without a fault.</summary>
	[Test]
	public void StaysUnattachedWhenTheConsoleCannotBeAttached() {
		// This process has no console after the set-up, so attaching to it fails
		using var self = Process.GetCurrentProcess();
		var scope = default(AttachToCommandPromptScope);
		Assert.That(() => scope = new AttachToCommandPromptScope(self), Throws.Nothing);
		Assert.That(scope.IsAttached, Is.False);
		Assert.That(scope.Dispose, Throws.Nothing);
	}

	/// <summary>No shell gives an unattached scope.</summary>
	[Test]
	public void StaysUnattachedWithoutAShell() {
		var scope = new AttachToCommandPromptScope(null);
		Assert.That(scope.IsAttached, Is.False);
		Assert.That(scope.Dispose, Throws.Nothing);
	}

	private static SafeFileHandle OpenConsoleScreen()
		=> WinAPI.KERNEL32.CreateFile("CONOUT$", WinAPI.KERNEL32.GENERIC_READ | WinAPI.KERNEL32.GENERIC_WRITE, FileShare.ReadWrite, IntPtr.Zero, FileMode.Open, 0U, IntPtr.Zero);

	private static async Task<Process> StartWindowlessShellAsync() {
		// The prompt gets a console of its own without a window, and its answer shows that it runs
		var shell = Process.Start(new ProcessStartInfo("cmd.exe", "/q /k echo ready") {
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardInput = true,
			RedirectStandardOutput = true
		});
		Assert.That(await shell.StandardOutput.ReadLineAsync(), Is.EqualTo("ready"));
		return shell;
	}
}
