// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// Tests the events by which a <see cref="KademliaNode"/> tells of the pairs that enter and leave its storages and of the contacts that enter and
/// leave its routing table, which let a screen follow a node without polling it.
/// </summary>
[TestFixture]
public class KademliaNodeEventTests {
	// Short timeouts keep failures quick on loopback, nodes on one host share an address, and maintenance stays out of the tests' way
	private static readonly KademliaSettings TestSettings = KademliaSettings.Default with {
		RequestTimeout = TimeSpan.FromMilliseconds(500),
		MaintenanceInterval = TimeSpan.FromMinutes(30),
		MaxPeersPerAddress = KademliaSettings.Default.MaxPeers
	};

	/// <summary>A node tells of a new pair and of another value for a key, in the storage that took it, and not of a value stored again.</summary>
	[Test]
	public async Task ValueStoredTellsOfNewPairsAndOtherValues() {
		// Two nodes that know each other, whose stored pairs the test records
		await using var network = await KademliaTestNetwork.CreateAsync(2, TestSettings);
		var (publisher, holder) = (network[0], network[1]);
		Assert.That(() => publisher.RoutingTable.Count, Is.EqualTo(1).After(5000, 10));
		var stored = new SynchronizedList<(IKademliaStorage Storage, KademliaStoredValue Pair)>();
		foreach (var node in network.Nodes)
			node.ValueStored += (storage, pair) => stored.Add((storage, pair));

		// A published pair is told of once by its publisher and once by the node that holds its replica
		var key = KademliaID.Random();
		await publisher.StoreAsync(key, [1]);
		Assert.That(stored.ToArray().Select(x => (x.Storage, x.Pair.Key)),
			Is.EquivalentTo(new[] { (publisher.OriginatorStorage, key), (holder.ReplicaStorage, key) }));

		// The same value again tells of nothing, and another value is told of by both
		await publisher.StoreAsync(key, [1]);
		Assert.That(stored.Count, Is.EqualTo(2));
		await publisher.StoreAsync(key, [2]);
		Assert.That(stored.ToArray().Skip(2).Select(x => x.Storage), Is.EquivalentTo(new[] { publisher.OriginatorStorage, holder.ReplicaStorage }));
		Assert.That(stored.ToArray().Skip(2).Select(x => x.Pair.Value), Is.All.EqualTo(new byte[] { 2 }));
	}

	/// <summary>A node tells of each expired copy it removes, and never of the pairs it published.</summary>
	[Test]
	public async Task ValueRemovedTellsOfExpiredCopies() {
		// Two nodes that know each other on a clock that the test moves, whose removed pairs the test records
		var clock = new ManualTimeProvider();
		await using var network = await KademliaTestNetwork.CreateAsync(2, TestSettings, clock);
		var (publisher, holder) = (network[0], network[1]);
		Assert.That(() => publisher.RoutingTable.Count, Is.EqualTo(1).After(5000, 10));
		var removed = new SynchronizedList<(IKademliaStorage Storage, KademliaStoredValue Pair)>();
		foreach (var node in network.Nodes)
			node.ValueRemoved += (storage, pair) => removed.Add((storage, pair));
		var key = KademliaID.Random();
		await publisher.StoreAsync(key, [3]);

		// Before the lifetime ends expiry removes nothing, and once it has ended the holder tells of its replica once
		foreach (var node in network.Nodes)
			node.ExpireValues();
		Assert.That(removed.Count, Is.Zero);
		clock.Advance(TestSettings.ValueLifetime);
		foreach (var node in network.Nodes) {
			node.ExpireValues();
			node.ExpireValues();
		}
		Assert.That(removed.ToArray().Select(x => (x.Storage, x.Pair.Key)), Is.EqualTo(new[] { (holder.ReplicaStorage, key) }));
		Assert.That(publisher.OriginatorStorage.Count, Is.EqualTo(1));
	}

	/// <summary>A node's routing table tells of the contact that joins the node's network.</summary>
	[Test]
	public async Task RoutingTableTellsOfContactsThatJoin() {
		// A node alone, whose new contacts the test records
		await using var network = await KademliaTestNetwork.CreateAsync(1, TestSettings);
		var first = network[0];
		var added = new SynchronizedList<KademliaContact>();
		first.RoutingTable.ContactAdded += added.Add;

		// A second node joins, and the first tells of it once it has answered the first node's ping
		await network.AddAsync(1, TestSettings);
		Assert.That(() => added.ToArray(), Is.EqualTo(new[] { network[1].Contact }).After(5000, 10));
	}

	/// <summary>A subscriber that throws keeps neither the other subscribers from hearing nor the node from its work.</summary>
	[Test]
	public async Task FailingSubscriberAffectsNothingElse() {
		// Two nodes that know each other, where each event of the first has a subscriber that throws before one that counts
		await using var network = await KademliaTestNetwork.CreateAsync(2, TestSettings);
		var (publisher, holder) = (network[0], network[1]);
		Assert.That(() => publisher.RoutingTable.Count, Is.EqualTo(1).After(5000, 10));
		var heard = new Synchronized<int>(0);
		publisher.ValueStored += (_, _) => throw new InvalidOperationException("The subscriber was told to fail");
		publisher.ValueStored += (_, _) => {
			// The read and the write form one step
			using (heard.EnterWriteScope())
				heard.Value++;
		};

		// The pair is published and stored at the other node all the same
		var key = KademliaID.Random();
		Assert.That(await publisher.StoreAsync(key, [1]), Is.EqualTo(new[] { holder.Contact }));
		Assert.That(heard.Value, Is.EqualTo(1));
		Assert.That(holder.ReplicaStorage.TryGet(key, out _), Is.True);
	}
}
