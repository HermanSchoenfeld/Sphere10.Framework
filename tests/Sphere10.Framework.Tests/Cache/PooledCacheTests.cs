// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests.Cache;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class PooledCacheTests {

	[Test]
	public void DisallowInconsistentMaxSize() {
		var pool = new PooledCacheReaper(10);
		using var cache1 = new ActionCache<int, int>(x => x, sizeEstimator: x => x, maxCapacity: 10, reapStrategy: CacheReapPolicy.LeastUsed, reaper: pool);
		Assert.That(() => new ActionCache<string, string>(x => x, sizeEstimator: x => x.Length, maxCapacity: 11, reapStrategy: CacheReapPolicy.Smallest, reaper: pool), Throws.ArgumentException);
	}


	[Test]
	public void Exhausted_RequestdSpaceTooLarge() {
		var pool = new PooledCacheReaper(10);
		using var cache1 = new ActionCache<int, int>(x => x, sizeEstimator: x => x, maxCapacity: 10, reapStrategy: CacheReapPolicy.LeastUsed, reaper: pool);
		using var cache2 = new ActionCache<string, string>(x => x, sizeEstimator: x => x.Length, maxCapacity: 10, reapStrategy: CacheReapPolicy.Smallest, reaper: pool);

		var _1 = cache1.Get(9); // allocated 9 bytes, total 9
		var _2 = cache2.Get("0"); // allocated 1 bytes, total 10 (pool exhausted now)
		Assert.That(() => cache1.Get(11), Throws.InvalidOperationException); // allocated 11 bytes, too much
		Assert.That(_1.Traits.HasFlag(CachedItemTraits.Purged), Is.False);
		Assert.That(_2.Traits.HasFlag(CachedItemTraits.Purged), Is.False);
	}

	[Test]
	public void Exhausted_NotEnoughSpaceDueToUnpurgable() {
		var pool = new PooledCacheReaper(10);
		using var cache1 = new ActionCache<int, int>(x => x, sizeEstimator: x => x, maxCapacity: 10, reapStrategy: CacheReapPolicy.LeastUsed, reaper: pool);
		using var cache2 = new ActionCache<string, string>(x => x, sizeEstimator: x => x.Length, maxCapacity: 10, reapStrategy: CacheReapPolicy.Smallest, reaper: pool);

		var _1 = cache1.Get(9); // allocated 9 bytes, total 9
		var _2 = cache2.Get("0"); // allocated 1 bytes, total 10 (pool exhausted now)
		_2.CanPurge = false;
		Assert.That(() => cache1.Get(10), Throws.InvalidOperationException); // allocated 10 bytes, but can't purge _2
		Assert.That(_1.Traits.HasFlag(CachedItemTraits.Purged), Is.True); // purged this one whilst trying to free space
		Assert.That(_2.Traits.HasFlag(CachedItemTraits.Purged), Is.False); // didn't purge this one, then failed and threw
	}

	[Test]
	public void Simple_1() {
		var pool = new PooledCacheReaper(10);
		using var cache1 = new ActionCache<int, int>(x => x, sizeEstimator: x => x, maxCapacity: 10, reapStrategy: CacheReapPolicy.LeastUsed, reaper: pool);
		using var cache2 = new ActionCache<string, string>(x => x, sizeEstimator: x => x.Length, maxCapacity: 10, reapStrategy: CacheReapPolicy.Smallest, reaper: pool);

		var _1 = cache1.Get(9); // allocated 9 bytes, total 9
		Assert.That(cache1.CurrentSize, Is.EqualTo(9));
		Assert.That(pool.CurrentSize, Is.EqualTo(9));

		var _2 = cache2.Get("0"); // allocated 1 bytes, total 10 (pool full now)
		Assert.That(cache1.CurrentSize, Is.EqualTo(9));
		Assert.That(cache2.CurrentSize, Is.EqualTo(1));
		Assert.That(pool.CurrentSize, Is.EqualTo(10));

		var _3 = cache1.Get(1); // allocated 1 bytes, will reap _1 but not _2
		Assert.That(cache1.CurrentSize, Is.EqualTo(1));
		Assert.That(cache2.CurrentSize, Is.EqualTo(1));
		Assert.That(pool.CurrentSize, Is.EqualTo(2));

		Assert.That(_1.Traits.HasFlag(CachedItemTraits.Purged), Is.True);
		Assert.That(_2.Traits.HasFlag(CachedItemTraits.Purged), Is.False);
		Assert.That(_3.Traits.HasFlag(CachedItemTraits.Purged), Is.False);
	}

	[Test]
	public void Simple_2() {
		var pool = new PooledCacheReaper(10);
		using var cache1 = new ActionCache<int, int>(x => x, sizeEstimator: x => x, maxCapacity: 10, reapStrategy: CacheReapPolicy.LeastUsed, reaper: pool);
		using var cache2 = new ActionCache<string, string>(x => x, sizeEstimator: x => x.Length, maxCapacity: 10, reapStrategy: CacheReapPolicy.Smallest, reaper: pool);

		var _1 = cache1.Get(9); // allocated 9 bytes, total 9
		Assert.That(cache1.CurrentSize, Is.EqualTo(9));
		Assert.That(cache2.CurrentSize, Is.EqualTo(0));
		Assert.That(pool.CurrentSize, Is.EqualTo(9));

		var _2 = cache2.Get("0"); // allocated 1 bytes, total 10 (pool full now)
		Assert.That(cache1.CurrentSize, Is.EqualTo(9));
		Assert.That(cache2.CurrentSize, Is.EqualTo(1));
		Assert.That(pool.CurrentSize, Is.EqualTo(10));

		var _3 = cache1.Get(10); // allocated 10 bytes, needs to reap _1 and _2
		Assert.That(cache1.CurrentSize, Is.EqualTo(10));
		Assert.That(cache2.CurrentSize, Is.EqualTo(0));
		Assert.That(pool.CurrentSize, Is.EqualTo(10));

		Assert.That(_1.Traits.HasFlag(CachedItemTraits.Purged), Is.True);
		Assert.That(_2.Traits.HasFlag(CachedItemTraits.Purged), Is.True);
		Assert.That(_3.Traits.HasFlag(CachedItemTraits.Purged), Is.False);
	}

	[Test]
	public void Integration([Values(10, 100)] int numCaches, [Values(100, 1000, 1000000)] int maxCapacity, [Values(1000)] int numIterations) {
		var pool = new PooledCacheReaper(maxCapacity);

		var caches = new ActionCache<int, int>[numCaches];
		var maxSizeEver = new Synchronized<long>(0);
		var maxItemCountEver = new Synchronized<long>(0);
		var removes = new Synchronized<int>(0);
		for (var i = 0; i < numCaches; i++) {
			caches[i] = new ActionCache<int, int>(x => x, sizeEstimator: x => x, maxCapacity: maxCapacity, reapStrategy: CacheReapPolicy.LeastUsed, reaper: pool);
			caches[i].ItemRemoved += (key, cachedValue) => {
				using (removes.EnterWriteScope())
					removes.Value++;
			};
			caches[i].ItemFetched += (key, cachedValue) => {
				// The pool is read before the scopes, so no cache lock is taken under them
				var size = pool.CurrentSize;
				var itemCount = pool.TotalItemCount;
				using (maxSizeEver.EnterWriteScope())
					maxSizeEver.Value = Math.Max(maxSizeEver.Value, size);
				using (maxItemCountEver.EnterWriteScope())
					maxItemCountEver.Value = Math.Max(maxItemCountEver.Value, itemCount);
			};
		}
		try {
			var tasks = caches.Select((cache, index) => Task.Run(() => CacheLoop(cache))).ToArray();
			Task.WaitAll(tasks);
			Assert.That(maxSizeEver.Value, Is.LessThanOrEqualTo(maxCapacity));
			Assert.That(pool.CurrentSize, Is.EqualTo(caches.Sum(cache => cache.CurrentSize)));
			Assert.That(pool.TotalItemCount, Is.EqualTo(caches.Sum(cache => (long)cache.ItemCount)));
			TestContext.WriteLine($"Max Size Reached: {maxSizeEver.Value}, Total Removes: {removes.Value}, Max Item Count Reached: {maxItemCountEver.Value}");
		} finally {
			foreach (var cache in caches)
				cache.Dispose();
		}

		void CacheLoop(ICache<int, int> cache) {
			for (var i = 0; i < numIterations; i++) {
				var value = cache[i % maxCapacity];
			}
		}
	}

}

