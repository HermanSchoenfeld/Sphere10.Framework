// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
public class SynchronizedSetTests : SetTestsBase {
	protected override IDisposable CreateSet<TValue>(IEqualityComparer<TValue> comparer, out ISet<TValue> set) {
		set = new SynchronizedSet<TValue>(comparer ?? EqualityComparer<TValue>.Default);
		return Disposables.None;
	}

	[Test]
	public void EveryMemberWaitsForAWriteScopeHeldElsewhere() {
		var set = new SynchronizedSet<int> { 1, 2, 3 };
		var members = new Action[] {
			() => set.Add(4),
			() => set.Remove(1),
			() => set.Clear(),
			() => _ = set.Contains(2),
			() => _ = set.Count,
			() => _ = set.IsReadOnly,
			() => set.CopyTo(new int[16], 0),
			() => set.UnionWith(new[] { 5 }),
			() => set.ExceptWith(new[] { 5 }),
			() => set.IntersectWith(new[] { 2 }),
			() => set.SymmetricExceptWith(new[] { 6 }),
			() => _ = set.IsSubsetOf(new[] { 2 }),
			() => _ = set.IsSupersetOf(new[] { 2 }),
			() => _ = set.IsProperSubsetOf(new[] { 2 }),
			() => _ = set.IsProperSupersetOf(new[] { 2 }),
			() => _ = set.Overlaps(new[] { 2 }),
			() => _ = set.SetEquals(new[] { 2 }),
		};
		foreach (var member in members) {
			Task call;
			using (set.EnterWriteScope()) {
				call = Task.Run(member);
				Assert.That(call.Wait(TimeSpan.FromMilliseconds(100)), Is.False, "A member ran while another thread held the write scope.");
			}
			Assert.That(call.Wait(TimeSpan.FromSeconds(5)), Is.True, "A member did not run after the write scope was released.");
		}
	}

	[Test]
	public async Task ConcurrentAddsAndRemovesLoseNothing() {
		const int Threads = 8;
		const int PerThread = 5000;
		var set = new SynchronizedSet<int>();
		await Task.WhenAll(Enumerable.Range(0, Threads).Select(thread => Task.Run(() => {
			for (var i = 0; i < PerThread; i++) {
				var item = thread * PerThread + i;
				Assert.That(set.Add(item), Is.True);
				if (i % 2 == 1)
					Assert.That(set.Remove(item), Is.True);
			}
		})));
		Assert.That(set.Count, Is.EqualTo(Threads * PerThread / 2));
		Assert.That(set.All(item => item % 2 == 0), Is.True);
	}

	[Test]
	public void SetOperationWithItselfRunsUnderItsOwnLock() {
		var set = new SynchronizedSet<int> { 1, 2, 3 };
		set.UnionWith(set);
		Assert.That(set.SetEquals(set), Is.True);
		Assert.That(set.Count, Is.EqualTo(3));
	}
}
