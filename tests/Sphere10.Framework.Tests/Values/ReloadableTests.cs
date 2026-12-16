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

/// <summary><see cref="ReloadableBase{T}"/> through a derived type and through its delegate variant: when it loads, what invalidation releases and that
/// concurrent first reads load once.</summary>
[TestFixture]
public class ReloadableTests {
	[Test]
	public void ADerivedReloadableLoadsOnTheFirstReadAndAgainOnlyAfterItWasInvalidated() {
		// Constructing the future and describing it load nothing
		var future = new CountingReloadable();
		Assert.That(future.Loaded, Is.False, "Nothing is loaded before the first read.");
		Assert.That(future.Loads, Is.Zero);
		Assert.That(future.ToString(), Is.EqualTo("Future value has not currently been determined"));

		// The first read loads, and the reads after it return what was loaded
		Assert.That(future.Value, Is.EqualTo(1));
		Assert.That(future.Value, Is.EqualTo(1));
		Assert.That(future.Loads, Is.EqualTo(1), "Later reads return the held value.");
		Assert.That(future.Loaded, Is.True);
		Assert.That(future.ToString(), Is.EqualTo("1"));

		// Invalidation releases the value, and the next read loads again
		future.Invalidate();
		Assert.That(future.Loaded, Is.False);
		Assert.That(future.Loads, Is.EqualTo(1), "Invalidation alone loads nothing.");
		Assert.That(future.Value, Is.EqualTo(2));
		Assert.That(future.Loads, Is.EqualTo(2));
		Assert.That(future.Released, Is.EqualTo(new[] { 1 }), "The invalidated value is released once.");

		// Only the first of two invalidations finds a value to release
		future.Invalidate();
		future.Invalidate();
		Assert.That(future.Released, Is.EqualTo(new[] { 1, 2 }), "Invalidating an unloaded future releases nothing.");
	}

	[Test]
	public void TheDelegateVariantLoadsThroughItsDelegateAndReloadsAfterInvalidation() {
		var loads = 0;
		var future = Tools.Values.Future.Reloadable(() => ++loads);
		Assert.That(future, Is.InstanceOf<ReloadableBase<int>>());
		Assert.That(future.Loaded, Is.False);
		Assert.That(future.Value, Is.EqualTo(1));
		Assert.That(future.Value, Is.EqualTo(1));
		future.Invalidate();
		Assert.That(future.Loaded, Is.False);
		Assert.That(future.Value, Is.EqualTo(2));
		Assert.That(Reloadable<int>.From(() => 7).Value, Is.EqualTo(7));
	}

	[Test]
	public void InvalidationDisposesADisposableValueAndEveryElementOfADisposableArray() {
		// A single disposable value
		var single = Tools.Values.Future.Reloadable(() => new Resource());
		var first = single.Value;
		single.Invalidate();
		Assert.That(first.Disposals, Is.EqualTo(1));
		Assert.That(single.Value, Is.Not.SameAs(first), "The next read loads a new value.");

		// An array of disposable values
		var many = Tools.Values.Future.Reloadable<IDisposable[]>(() => new IDisposable[] { new Resource(), new Resource() });
		var loaded = many.Value.Cast<Resource>().ToArray();
		many.Invalidate();
		Assert.That(loaded.Select(resource => resource.Disposals), Is.EqualTo(new[] { 1, 1 }));

		// A future that was never read
		var unread = Tools.Values.Future.Reloadable(() => new Resource());
		unread.Invalidate();
		Assert.That(unread.Loaded, Is.False, "A future that was never read has nothing to dispose.");
	}

	[Test]
	public void ConcurrentFirstReadsLoadOnce() {
		var future = new CountingReloadable { LoadDelay = TimeSpan.FromMilliseconds(50) };
		using var start = new ManualResetEventSlim(false);
		var readers = Enumerable.Range(0, 16).Select(_ => Task.Run(() => {
			start.Wait();
			return future.Value;
		})).ToArray();
		start.Set();
		Task.WaitAll(readers);
		Assert.That(future.Loads, Is.EqualTo(1));
		Assert.That(readers.Select(reader => reader.Result).Distinct(), Is.EqualTo(new[] { 1 }));
	}

	#region Inner Types

	/// <summary>A reloadable that counts its loads, returns the count as its value and records the values it was asked to release.</summary>
	private sealed class CountingReloadable : ReloadableBase<int> {
		private readonly Synchronized<int> _loads = new(0);

		public int Loads => _loads.Value;

		public TimeSpan LoadDelay { get; init; }

		public List<int> Released { get; } = new();

		protected override int Load() {
			if (LoadDelay > TimeSpan.Zero)
				Thread.Sleep(LoadDelay);
			using (_loads.EnterWriteScope())
				return ++_loads.Value;
		}

		protected override void Release(int value) => Released.Add(value);
	}

	/// <summary>A value that counts how often it was disposed.</summary>
	private sealed class Resource : IDisposable {
		public int Disposals { get; private set; }

		public void Dispose() => Disposals++;
	}

	#endregion
}
