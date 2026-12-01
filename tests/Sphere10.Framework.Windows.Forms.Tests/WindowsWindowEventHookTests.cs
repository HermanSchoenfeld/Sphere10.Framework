// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Forms.Tests;

[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class WindowsWindowEventHookTests {
	[Test]
	public void RaisesAWindowsShowAndHideOnTheInstallingThreadUntilItIsUninstalled() {
		using var hook = Tools.Windows.Hooks.CreateWindowEventHook(WinAPI.USER32.EVENT_OBJECT_SHOW, WinAPI.USER32.EVENT_OBJECT_HIDE);
		Assert.That(hook.FirstEvent, Is.EqualTo(WinAPI.USER32.EVENT_OBJECT_SHOW));
		Assert.That(hook.LastEvent, Is.EqualTo(WinAPI.USER32.EVENT_OBJECT_HIDE));
		Assert.That(hook.IsInstalled, Is.False, "A created hook is not installed.");
		var installer = Environment.CurrentManagedThreadId;
		var events = new List<WindowsWindowEvent>();
		var threads = new HashSet<int>();
		hook.EventRaised += change => {
			events.Add(change);
			threads.Add(Environment.CurrentManagedThreadId);
		};

		hook.InstallHook();
		Assert.That(hook.IsInstalled, Is.True);
		Assert.That(hook.InstallHook, Throws.InvalidOperationException);

		// The window stays off screen and never takes the focus; its show and hide are still accessible events.
		using var window = new QuietWindow { Text = "Window event fixture", StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(-30000, -30000, 300, 200) };
		window.Show();
		PumpUntil(() => events.Any(change => change.Window == window.Handle && change.EventType == WinAPI.USER32.EVENT_OBJECT_SHOW && change.IsWindowObject), "Showing a window raises its show event.");
		window.Hide();
		PumpUntil(() => events.Any(change => change.Window == window.Handle && change.EventType == WinAPI.USER32.EVENT_OBJECT_HIDE && change.IsWindowObject), "Hiding a window raises its hide event.");
		Assert.That(threads, Is.EquivalentTo(new[] { installer }), "Events are raised on the thread that installed the hook.");
		Assert.That(events.Select(change => change.EventType), Has.All.InRange(hook.FirstEvent, hook.LastEvent));

		hook.UninstallHook();
		Assert.That(hook.IsInstalled, Is.False);
		Assert.That(hook.UninstallHook, Throws.Nothing);
		// Events queued before the hook was removed may still arrive; none follows a change made afterwards.
		Pump(200);
		var seen = events.Count;
		window.Show();
		Pump(300);
		Assert.That(events, Has.Count.EqualTo(seen));
	}

	[Test]
	public void ReinstallsAfterUninstallAndRejectsAnInvertedRange() {
		using var hook = new WindowsWindowEventHook(WinAPI.USER32.EVENT_OBJECT_CREATE, WinAPI.USER32.EVENT_OBJECT_LOCATIONCHANGE);
		hook.InstallHook();
		hook.UninstallHook();
		hook.InstallHook();
		Assert.That(hook.IsInstalled, Is.True);
		hook.Dispose();
		Assert.That(hook.IsInstalled, Is.False, "Disposing removes the hook.");
		Assert.That(() => new WindowsWindowEventHook(WinAPI.USER32.EVENT_OBJECT_HIDE, WinAPI.USER32.EVENT_OBJECT_SHOW), Throws.ArgumentException);
	}

	[Test]
	public void AHookThatSkipsItsOwnProcessReceivesNoEventOfThisProcessesWindowsWhileAnotherHookDoes() {
		// Two hooks over the same events on this thread; only one leaves out what this process generates
		using var plain = Tools.Windows.Hooks.CreateWindowEventHook(WinAPI.USER32.EVENT_OBJECT_SHOW, WinAPI.USER32.EVENT_OBJECT_HIDE);
		using var skipping = Tools.Windows.Hooks.CreateWindowEventHook(WinAPI.USER32.EVENT_OBJECT_SHOW, WinAPI.USER32.EVENT_OBJECT_HIDE);
		Assert.That(skipping.SkipOwnProcess, Is.False, "A hook sees its own process unless told otherwise.");
		skipping.SkipOwnProcess = true;
		var seen = new List<WindowsWindowEvent>();
		var skipped = new List<WindowsWindowEvent>();
		plain.EventRaised += seen.Add;
		skipping.EventRaised += skipped.Add;
		plain.InstallHook();
		skipping.InstallHook();
		Assert.That(() => skipping.SkipOwnProcess = false, Throws.InvalidOperationException, "The choice is made before the hook is installed.");

		// A window of this process with a child control, shown and hidden: the burst a tab change makes in miniature
		using var window = new QuietWindow { Text = "Own process fixture", StartPosition = FormStartPosition.Manual };
		window.Bounds = new Rectangle(-30000, -30000, 300, 200);
		var child = new Button { Text = "Child" };
		window.Controls.Add(child);
		bool Saw(Control control, uint eventType) => seen.Any(change => change.Window == control.Handle && change.EventType == eventType);
		window.Show();
		PumpUntil(() => Saw(window, WinAPI.USER32.EVENT_OBJECT_SHOW), "The plain hook sees this process's window shown.");
		child.Hide();
		PumpUntil(() => Saw(child, WinAPI.USER32.EVENT_OBJECT_HIDE), "The plain hook sees this process's control hidden.");
		window.Hide();
		PumpUntil(() => Saw(window, WinAPI.USER32.EVENT_OBJECT_HIDE), "The plain hook sees this process's window hidden.");
		Pump(200);

		// Other processes' events may reach both; nothing of this process's windows reached the hook that skips them
		var own = new HashSet<IntPtr> { window.Handle, child.Handle };
		Assert.That(skipped.Where(change => own.Contains(change.Window)), Is.Empty);
		bool IsOwn(IntPtr handle) => WinAPI.USER32.GetWindowThreadProcessId(handle, out var process) != 0 && process == (uint)Environment.ProcessId;
		Assert.That(skipped.Where(change => IsOwn(change.Window)), Is.Empty);
	}

	private static void Pump(int milliseconds) {
		var watch = Stopwatch.StartNew();
		while (watch.ElapsedMilliseconds < milliseconds) {
			System.Windows.Forms.Application.DoEvents();
			Thread.Sleep(5);
		}
	}

	private static void PumpUntil(Func<bool> condition, string message) {
		var watch = Stopwatch.StartNew();
		while (!condition()) {
			Assert.That(watch.ElapsedMilliseconds, Is.LessThanOrEqualTo(5000), message);
			System.Windows.Forms.Application.DoEvents();
			Thread.Sleep(5);
		}
	}

	#region Inner Types
	private sealed class QuietWindow : Form {
		protected override bool ShowWithoutActivation => true;
	}
	#endregion
}
