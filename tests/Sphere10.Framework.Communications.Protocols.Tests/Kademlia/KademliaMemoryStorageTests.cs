// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// Tests <see cref="KademliaMemoryStorage"/>: the write scope that makes several of its members one step, and the usage it keeps.
/// </summary>
[TestFixture]
public class KademliaMemoryStorageTests {

	/// <summary>
	/// The thread that holds the write scope reads and writes the storage through its members, while a write from another thread waits for the scope
	/// to close.
	/// </summary>
	[Test]
	public async Task WriteScopeMakesSeveralMembersOneStep() {
		// One thread takes the write scope and uses every member under it
		var storage = new KademliaMemoryStorage();
		var key = KademliaID.Random();
		var first = new KademliaStoredValue(key, [1], DateTime.UnixEpoch, DateTime.UnixEpoch.AddHours(1));
		var other = new KademliaStoredValue(KademliaID.Random(), [2, 3], DateTime.UnixEpoch, DateTime.UnixEpoch.AddHours(1));
		Task write;
		using (storage.EnterWriteScope()) {
			Assert.That(storage.TryGet(key, out _), Is.False);
			storage.Set(first);
			Assert.That(storage.Usage, Is.EqualTo(new KademliaStorageUsage(1, 1)));
			Assert.That(storage.GetAll(), Is.EqualTo(new[] { first }));

			// Another thread's write does not get in while the scope is open
			write = Task.Run(() => storage.Set(other));
			Assert.That(async () => await write.WaitAsync(TimeSpan.FromMilliseconds(300)), Throws.InstanceOf<TimeoutException>());
			Assert.That(storage.Count, Is.EqualTo(1));
			Assert.That(storage.Remove(key), Is.True);
		}

		// Once the scope has closed, the other write goes through
		await write.WaitAsync(TimeSpan.FromSeconds(5));
		Assert.That(storage.GetAll(), Is.EqualTo(new[] { other }));
	}

	/// <summary>The usage in total and for each source follows every addition, replacement and removal.</summary>
	[Test]
	public void UsageFollowsEveryChange() {
		// A pair from one source and a pair without a source
		var storage = new KademliaMemoryStorage();
		var (first, second) = (IPAddress.Parse("192.0.2.1"), IPAddress.Parse("192.0.2.2"));
		var stored = new KademliaStoredValue(KademliaID.Random(), new byte[10], DateTime.UnixEpoch, DateTime.UnixEpoch.AddHours(1), first);
		var own = new KademliaStoredValue(KademliaID.Random(), new byte[5], DateTime.UnixEpoch, DateTime.UnixEpoch.AddHours(1));
		storage.Set(stored);
		storage.Set(own);
		Assert.That(storage.Usage, Is.EqualTo(new KademliaStorageUsage(2, 15)));
		Assert.That(storage.GetUsage(first), Is.EqualTo(new KademliaStorageUsage(1, 10)));

		// A shorter value from the second source replaces the first source's pair
		storage.Set(stored with { Value = new byte[4], Source = second });
		Assert.That(storage.Usage, Is.EqualTo(new KademliaStorageUsage(2, 9)));
		Assert.That(storage.GetUsage(first), Is.EqualTo(KademliaStorageUsage.None));
		Assert.That(storage.GetUsage(second), Is.EqualTo(new KademliaStorageUsage(1, 4)));

		// Setting a pair over another and removing a pair take their usage away
		storage.Set(own with { Value = new byte[7] });
		Assert.That(storage.Usage, Is.EqualTo(new KademliaStorageUsage(2, 11)));
		Assert.That(storage.Remove(stored.Key), Is.True);
		Assert.That(storage.Usage, Is.EqualTo(new KademliaStorageUsage(1, 7)));
		Assert.That(storage.GetUsage(second), Is.EqualTo(KademliaStorageUsage.None));
	}

	/// <summary>Removing by key takes the pair held there, whichever pair it is, and tells when none was held.</summary>
	[Test]
	public void RemoveTakesThePairUnderItsKey() {
		// A pair is stored, then stored again
		var storage = new KademliaMemoryStorage();
		var pair = new KademliaStoredValue(KademliaID.Random(), [1], DateTime.UnixEpoch, DateTime.UnixEpoch.AddHours(1));
		storage.Set(pair);
		storage.Set(pair with { StoredOn = pair.StoredOn.AddMinutes(1) });

		// The key holds one pair, which is removed once
		Assert.That(storage.Count, Is.EqualTo(1));
		Assert.That(storage.Remove(pair.Key), Is.True);
		Assert.That(storage.Remove(pair.Key), Is.False);
		Assert.That(storage.Count, Is.Zero);
	}
}
