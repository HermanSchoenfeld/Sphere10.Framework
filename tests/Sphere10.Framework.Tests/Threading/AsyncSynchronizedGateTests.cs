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
public class AsyncSynchronizedGateTests {
	[Test]
	public async Task DisposingAdmissionAcrossAwaitAdmitsOnlyNextQueuedCaller() {
		var gate = new AsyncSynchronizedGate();
		var first = await gate.EnterScopeAsync();
		var second = gate.EnterScopeAsync();
		var third = gate.EnterScopeAsync();
		Assert.That(second.IsCompleted, Is.False);
		Assert.That(third.IsCompleted, Is.False);
		await Task.Run(() => first.Dispose());
		var next = await second.WaitAsync(TimeSpan.FromSeconds(3));
		Assert.That(third.IsCompleted, Is.False);
		next.Dispose();
		using var last = await third.WaitAsync(TimeSpan.FromSeconds(3));
	}

	[Test]
	public async Task CancellationCannotLeakAdmissionOrBlockLaterCallers() {
		var gate = new AsyncSynchronizedGate();
		var held = await gate.EnterScopeAsync();
		using var cancellation = new CancellationTokenSource();
		var cancelled = gate.EnterScopeAsync(cancellation.Token);
		var following = gate.EnterScopeAsync();
		cancellation.Cancel();
		await Assert.ThatAsync(async () => await cancelled, Throws.InstanceOf<OperationCanceledException>());
		held.Dispose();
		using var admitted = await following.WaitAsync(TimeSpan.FromSeconds(3));
	}

	[Test]
	public async Task TryEnterScopeTakesAFreeGateAndRefusesAnOccupiedOneWithoutQueueing() {
		var gate = new AsyncSynchronizedGate();
		Assert.That(gate.TryEnterScope(out var admission), Is.True);
		Assert.That(gate.TryEnterScope(out _), Is.False);
		var queued = gate.EnterScopeAsync();
		Assert.That(queued.IsCompleted, Is.False);

		// The refused caller left nothing behind, so release hands admission to the queued caller
		admission.Dispose();
		var next = await queued.WaitAsync(TimeSpan.FromSeconds(3));
		Assert.That(gate.TryEnterScope(out _), Is.False);
		next.Dispose();
		Assert.That(gate.TryEnterScope(out var last), Is.True);
		last.Dispose();
	}

	[Test]
	public async Task TryEnterScopeAdmitsOneOfManyCallersAtATime() {
		var gate = new AsyncSynchronizedGate();
		var inside = new Synchronized<int>(0);
		var overlaps = new Synchronized<int>(0);
		var admitted = new Synchronized<int>(0);
		await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => {
			for (var i = 0; i < 2000; i++) {
				if (!gate.TryEnterScope(out var admission))
					continue;
				using (admission) {
					using (inside.EnterWriteScope()) {
						if (++inside.Value > 1)
							overlaps.Value++;
					}
					using (admitted.EnterWriteScope())
						admitted.Value++;
					using (inside.EnterWriteScope())
						inside.Value--;
				}
			}
		})));
		Assert.That(overlaps.Value, Is.Zero);
		Assert.That(admitted.Value, Is.GreaterThan(0));
	}
}
