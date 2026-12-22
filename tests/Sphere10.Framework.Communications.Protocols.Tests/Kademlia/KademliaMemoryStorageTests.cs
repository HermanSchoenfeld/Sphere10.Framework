// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>Tests the conditional writes of <see cref="KademliaMemoryStorage"/>, which keep a pair that was stored again since it was read.</summary>
[TestFixture]
public class KademliaMemoryStorageTests {

	/// <summary>A pair replaces only the pair it expects, and a null expectation adds a pair only under a free key.</summary>
	[Test]
	public void ReplaceSwapsOnlyTheExpectedPair() {
		// Three versions of one pair, of which the first is added to an empty storage
		var storage = new KademliaMemoryStorage();
		var key = KademliaID.Random();
		var first = new KademliaStoredValue(key, [1], DateTime.UnixEpoch, DateTime.UnixEpoch.AddHours(1));
		var second = first with { Value = [2] };
		var third = first with { Value = [3] };
		Assert.That(storage.Replace(null, first), Is.True);

		// The second replaces the first, after which neither the first nor a null expectation matches
		Assert.That(storage.Replace(first, second), Is.True);
		Assert.That(storage.Replace(first, third), Is.False);
		Assert.That(storage.Replace(null, third), Is.False);
		Assert.That(storage.TryGet(key, out var held), Is.True);
		Assert.That(held, Is.SameAs(second));
	}

	/// <summary>Removing a pair that was stored again since it was read keeps the newer pair.</summary>
	[Test]
	public void RemoveKeepsAPairStoredAgain() {
		// A pair is read, then stored again
		var storage = new KademliaMemoryStorage();
		var read = new KademliaStoredValue(KademliaID.Random(), [1], DateTime.UnixEpoch, DateTime.UnixEpoch.AddHours(1));
		storage.Set(read);
		var storedAgain = read with { StoredOn = read.StoredOn.AddMinutes(1) };
		storage.Set(storedAgain);

		// Only the pair still held is removed
		Assert.That(storage.Remove(read), Is.False);
		Assert.That(storage.Count, Is.EqualTo(1));
		Assert.That(storage.Remove(storedAgain), Is.True);
		Assert.That(storage.Count, Is.Zero);
	}
}
