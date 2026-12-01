// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Tests;

[TestFixture, NonParallelizable]
public class WindowsMessageLoopThreadTests {
	private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

	[Test]
	public void PostedWorkRunsOnTheLoopThreadInTheOrderPostedWithItsContextCurrent() {
		using var loop = Tools.Windows.Windowing.CreateMessageLoopThread("Loop test");
		var order = new List<int>();
		var threads = new HashSet<int>();
		SynchronizationContext seen = null;
		using var finished = new ManualResetEventSlim();
		for (var number = 0; number < 50; number++) {
			var captured = number;
			loop.Post(() => {
				order.Add(captured);
				threads.Add(Environment.CurrentManagedThreadId);
				seen = SynchronizationContext.Current;
			});
		}
		loop.Post(finished.Set);
		Assert.That(finished.Wait(Patience), Is.True);
		Assert.That(order, Is.EqualTo(Enumerable.Range(0, 50)));
		Assert.That(threads, Is.EquivalentTo(new[] { loop.ManagedThreadId }));
		Assert.That(loop.ManagedThreadId, Is.Not.EqualTo(Environment.CurrentManagedThreadId));
		Assert.That(loop.IsCurrentThread, Is.False);
		Assert.That(seen, Is.SameAs(loop.Context), "Work that awaits or publishes to the current context comes back to the loop.");
	}

	[Test]
	public void AWindowEventHookInstalledInPostedWorkReceivesEventsOnTheLoopThread() {
		// Out-of-context window events arrive only while the installing thread dispatches messages
		using var loop = Tools.Windows.Windowing.CreateMessageLoopThread("Loop test");
		var events = new ConcurrentQueue<(WindowsWindowEvent Change, int Thread)>();
		WindowsWindowEventHook hook = null;
		using var installed = new ManualResetEventSlim();
		loop.Post(() => {
			hook = Tools.Windows.Hooks.CreateWindowEventHook(WinAPI.USER32.EVENT_OBJECT_CREATE, WinAPI.USER32.EVENT_OBJECT_DESTROY);
			hook.EventRaised += change => events.Enqueue((change, Environment.CurrentManagedThreadId));
			hook.InstallHook();
			installed.Set();
		});
		Assert.That(installed.Wait(Patience), Is.True);
		try {
			// A window of this thread, never shown: its creation and destruction are accessible events all the same
			var window = WinAPI.USER32.CreateWindowExW(0, "Static", "Loop test window", WinAPI.USER32.WS_POPUP, -30000, -30000, 10, 10, IntPtr.Zero,
				IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
			Assert.That(window, Is.Not.EqualTo(IntPtr.Zero));
			Assert.That(WinAPI.USER32.DestroyWindow(window), Is.True);
			Assert.That(SpinWait.SpinUntil(() => events.Any(seen => seen.Change.Window == window
				&& seen.Change.EventType == WinAPI.USER32.EVENT_OBJECT_DESTROY), Patience), Is.True,
				"The loop dispatches the events of its hooks.");
			Assert.That(events.Select(seen => seen.Thread).Distinct(), Is.EquivalentTo(new[] { loop.ManagedThreadId }), "Events are raised on the loop thread.");
		} finally {
			using var removed = new ManualResetEventSlim();
			loop.Post(() => {
				hook.Dispose();
				removed.Set();
			});
			Assert.That(removed.Wait(Patience), Is.True);
		}
	}

	[Test]
	public void AFrameClockGivenTheLoopsContextRaisesItsFramesOnTheLoopThread() {
		using var loop = Tools.Windows.Windowing.CreateMessageLoopThread("Loop test");
		var threads = new ConcurrentQueue<int>();
		DisplayFrameClock clock = null;
		loop.Post(() => {
			clock = new DisplayFrameClock(loop.Context);
			clock.Frame += () => threads.Enqueue(Environment.CurrentManagedThreadId);
			clock.Start();
		});
		Assert.That(SpinWait.SpinUntil(() => threads.Count >= 5, Patience), Is.True);
		using var stopped = new ManualResetEventSlim();
		loop.Post(() => {
			clock.Dispose();
			stopped.Set();
		});
		Assert.That(stopped.Wait(Patience), Is.True);
		Assert.That(threads.Distinct(), Is.EquivalentTo(new[] { loop.ManagedThreadId }));
	}

	[Test]
	public void WorkThatThrowsIsReportedOnTheLoopThreadAndTheLoopCarriesOn() {
		using var loop = Tools.Windows.Windowing.CreateMessageLoopThread("Loop test");
		var reported = new ConcurrentQueue<(Exception Error, int Thread)>();
		loop.UnhandledException += error => reported.Enqueue((error, Environment.CurrentManagedThreadId));
		using var finished = new ManualResetEventSlim();
		loop.Post(() => throw new InvalidOperationException("Work failure."));
		loop.Post(finished.Set);
		Assert.That(finished.Wait(Patience), Is.True, "The loop runs the work after the one that threw.");
		Assert.That(reported, Has.Count.EqualTo(1));
		Assert.That(reported.Single().Error, Is.TypeOf<InvalidOperationException>().With.Message.EqualTo("Work failure."));
		Assert.That(reported.Single().Thread, Is.EqualTo(loop.ManagedThreadId));
	}

	[Test]
	public void SendingRunsTheWorkOnTheLoopAndGivesTheCallerWhatItThrew() {
		using var loop = Tools.Windows.Windowing.CreateMessageLoopThread("Loop test");
		var thread = 0;
		loop.Context.Send(_ => thread = Environment.CurrentManagedThreadId, null);
		Assert.That(thread, Is.EqualTo(loop.ManagedThreadId), "Sending waits for the loop to run the work.");
		Assert.That(() => loop.Context.Send(_ => throw new InvalidOperationException("Sent failure."), null),
			Throws.InvalidOperationException.With.Message.EqualTo("Sent failure."));

		// Sending from the loop's own work runs at once instead of waiting for the loop it is running on
		var nested = 0;
		loop.Context.Send(_ => loop.Context.Send(_ => nested = Environment.CurrentManagedThreadId, null), null);
		Assert.That(nested, Is.EqualTo(loop.ManagedThreadId));
	}

	[Test]
	public void DisposalRunsTheWorkAlreadyPostedEndsTheThreadAndRefusesMore() {
		var loop = Tools.Windows.Windowing.CreateMessageLoopThread("Loop test");
		var ran = 0;
		using var started = new ManualResetEventSlim();
		loop.Post(() => {
			started.Set();
			// Work in progress when disposal begins, with more queued behind it
			Thread.Sleep(200);
			ran++;
		});
		loop.Post(() => ran++);
		// Work may still post while the loop is ending, as an object disposing itself there does
		loop.Post(() => loop.Post(() => ran++));
		Assert.That(started.Wait(Patience), Is.True);
		loop.Dispose();
		Assert.That(ran, Is.EqualTo(3), "Disposal returns after the queued work has run.");
		Assert.That(() => loop.Post(() => ran++), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(() => loop.Context.Post(_ => ran++, null), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(loop.Dispose, Throws.Nothing);
		Assert.That(ran, Is.EqualTo(3));
	}

	[Test]
	public void DisposalFromTheLoopsOwnWorkEndsTheLoopAfterThatWork() {
		var loop = Tools.Windows.Windowing.CreateMessageLoopThread("Loop test");
		var after = false;
		using var finished = new ManualResetEventSlim();
		loop.Post(() => {
			loop.Dispose();
			after = true;
			finished.Set();
		});
		Assert.That(finished.Wait(Patience), Is.True);
		Assert.That(after, Is.True, "The work that disposed the loop ran to its end.");
		Assert.That(SpinWait.SpinUntil(() => {
			try {
				loop.Post(() => { });
				return false;
			} catch (ObjectDisposedException) {
				return true;
			}
		}, Patience), Is.True, "The loop ends once that work has returned.");
	}
}
