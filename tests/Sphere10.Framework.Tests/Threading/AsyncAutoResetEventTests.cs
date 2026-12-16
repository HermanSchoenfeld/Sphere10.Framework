// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class AsyncAutoResetEventTests {
	private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

	/// <summary>
	/// A signal that finds nobody waiting is kept for the next wait, and several such signals count as one. A wait of no time answers at
	/// once.
	/// </summary>
	[Test]
	public async Task SignalsWithoutAWaiter_AreKeptAsOne() {
		var signal = new AsyncAutoResetEvent();
		signal.Set();
		signal.Set();
		Assert.That(await signal.WaitAsync(TimeSpan.Zero), Is.True);
		var none = signal.WaitAsync(TimeSpan.Zero);
		Assert.That(none.IsCompleted, Is.True);
		Assert.That(await none, Is.False);
	}

	/// <summary>A wait whose token is cancelled already throws, even when a signal is kept, and the signal stays for the next wait.</summary>
	[Test]
	public async Task WaitWithACancelledToken_ThrowsAndLeavesTheSignal() {
		var signal = new AsyncAutoResetEvent();
		signal.Set();
		Assert.That(async () => await signal.WaitAsync(new CancellationToken(true)), Throws.InstanceOf<OperationCanceledException>());
		Assert.That(await signal.WaitAsync(TimeSpan.Zero), Is.True);
	}

	/// <summary>Each signal wakes one waiter, the one that has waited longest.</summary>
	[Test]
	public async Task Set_WakesTheLongestWaiterOnly() {
		var signal = new AsyncAutoResetEvent();
		var first = signal.WaitAsync(TimeSpan.FromSeconds(30));
		var second = signal.WaitAsync(TimeSpan.FromSeconds(30));
		signal.Set();
		Assert.That(await first.WaitAsync(Limit), Is.True);
		await Task.Delay(50);
		Assert.That(second.IsCompleted, Is.False);
		signal.Set();
		Assert.That(await second.WaitAsync(Limit), Is.True);
	}

	/// <summary>A wait whose time is up returns false and takes no signal, so the next signal reaches the next waiter.</summary>
	[Test]
	public async Task WaitThatTimesOut_TakesNoSignal() {
		var signal = new AsyncAutoResetEvent();
		Assert.That(await signal.WaitAsync(TimeSpan.FromMilliseconds(30)).WaitAsync(Limit), Is.False);
		var next = signal.WaitAsync(TimeSpan.FromSeconds(30));
		signal.Set();
		Assert.That(await next.WaitAsync(Limit), Is.True);
	}

	/// <summary>A cancelled wait throws, and the signal that follows goes to the waiter after it.</summary>
	[Test]
	public async Task CancelledWait_ThrowsAndTakesNoSignal() {
		var signal = new AsyncAutoResetEvent();
		using var cancellation = new CancellationTokenSource();
		var cancelled = signal.WaitAsync(cancellation.Token);
		var following = signal.WaitAsync(TimeSpan.FromSeconds(30));
		cancellation.Cancel();
		Assert.That(async () => await cancelled.WaitAsync(Limit), Throws.InstanceOf<OperationCanceledException>());
		signal.Set();
		Assert.That(await following.WaitAsync(Limit), Is.True);
	}

	/// <summary>Signals from many threads each wake one of as many waiters, and none is lost.</summary>
	[Test]
	public async Task SignalsFromManyThreads_WakeAsManyWaiters() {
		const int Count = 200;
		var signal = new AsyncAutoResetEvent();
		var waits = Enumerable.Range(0, Count).Select(_ => signal.WaitAsync(TimeSpan.FromSeconds(30))).ToArray();
		Parallel.For(0, Count, _ => signal.Set());
		var results = await Task.WhenAll(waits).WaitAsync(TimeSpan.FromSeconds(10));
		Assert.That(results, Is.All.True);
		Assert.That(await signal.WaitAsync(TimeSpan.Zero), Is.False);
	}
}
