// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// Tests networks of <see cref="KademliaNode"/> on loopback: joining, storing, finding, caching, handing over, republishing, expiry and the limits a
/// node puts on its peers.
/// </summary>
[TestFixture]
public class KademliaNodeTests {
	// Short timeouts keep failures quick on loopback, and maintenance stays out of the tests' way unless a test asks for it
	private static readonly KademliaSettings TestSettings = KademliaSettings.Default with {
		RequestTimeout = TimeSpan.FromMilliseconds(500),
		MaintenanceInterval = TimeSpan.FromMinutes(30)
	};

	/// <summary>Joining pings the first node, and each node records the other.</summary>
	[Test]
	public async Task JoiningRecordsBothNodes() {
		// The second node joins through the first
		await using var network = await KademliaTestNetwork.Create(2, TestSettings);
		var (first, second) = (network[0], network[1]);

		// A ping names the first node, and each table holds the other node at its real endpoint
		Assert.That(await second.Ping(first.LocalEndpoint), Is.EqualTo(first.Contact));
		Assert.That(first.RoutingTable.GetClosestContacts(second.ID, 5), Is.EqualTo(new[] { second.Contact }));
		Assert.That(second.RoutingTable.GetClosestContacts(first.ID, 5), Is.EqualTo(new[] { first.Contact }));
	}

	/// <summary>A published pair reaches exactly the k nodes closest to its key.</summary>
	[Test]
	public async Task StoredPairReachesTheKClosestNodes() {
		// Thirty-one nodes, of which one publishes
		await using var network = await KademliaTestNetwork.Create(31, TestSettings);
		var publisher = network[7];
		var key = KademliaID.Random();
		var storers = await publisher.Store(key, [1, 2, 3]);

		// The storers and the holders are the twenty nodes closest to the key, other than the publisher
		var expected = network.Nodes.Where(x => x != publisher).OrderBy(x => (x.ID ^ key).ToBigInteger()).Take(20).Select(x => x.Contact).ToArray();
		Assert.That(storers, Is.EquivalentTo(expected));
		Assert.That(network.Nodes.Where(x => x.ReplicaStorage.TryGet(key, out _)).Select(x => x.Contact), Is.EquivalentTo(expected));
		Assert.That(publisher.OriginatorStorage.TryGet(key, out _), Is.True);
	}

	/// <summary>Every node finds a published value by lookup, and a missing key yields null.</summary>
	[Test]
	public async Task EveryNodeFindsAPublishedValue() {
		// Small buckets make most nodes look the value up rather than hold it
		var settings = TestSettings with { BucketCapacity = 4, LookupParallelism = 2 };
		await using var network = await KademliaTestNetwork.Create(21, settings);
		var key = KademliaID.FromKey("greeting");
		var value = Encoding.UTF8.GetBytes("hello");
		var storers = await network[3].Store(key, value);
		Assert.That(storers, Has.Length.EqualTo(4));

		// Each node gets the value, and nobody has a key that was never published
		foreach (var node in network.Nodes)
			Assert.That(await node.FindValue(key), Is.EqualTo(value));
		Assert.That(await network[5].FindValue(KademliaID.FromKey("missing")), Is.Null);
	}

	/// <summary>A value lookup caches the value at the closest node that answered without it, for a lifetime halved per closer node.</summary>
	[Test]
	public async Task ValueLookupCachesAtTheClosestNodeWithoutTheValue() {
		// The key is the identifier farthest from the publisher, so the publisher stays out of the first lookup round
		await using var network = await KademliaTestNetwork.Create(11, TestSettings);
		var publisher = network[1];
		var key = publisher.ID ^ KademliaID.Max;
		await publisher.Store(key, [7, 7, 7]);

		// Only the holder closest to the key keeps the pair
		var holders = network.Nodes.Where(x => x != publisher).OrderBy(x => (x.ID ^ key).ToBigInteger()).ToArray();
		foreach (var holder in holders.Skip(1)) {
			Assert.That(holder.ReplicaStorage.TryGet(key, out var pair), Is.True);
			Assert.That(holder.ReplicaStorage.Remove(pair), Is.True);
		}

		// The farthest holder's lookup asks the three closest, and the second closest caches for half the lifetime as one node is closer
		Assert.That(await holders[^1].FindValue(key), Is.EqualTo(new byte[] { 7, 7, 7 }));
		Assert.That(holders[1].CacheStorage.TryGet(key, out var cached), Is.True);
		Assert.That(cached.ExpiresOn - cached.StoredOn, Is.EqualTo(TestSettings.ValueLifetime / 2));
		Assert.That(holders[2].CacheStorage.Count, Is.Zero);
	}

	/// <summary>A node that joins as the closest node to a key receives the pair from the node that was closest before it.</summary>
	[Test]
	public async Task NewNodeReceivesThePairsItIsClosestTo() {
		// A pair is published in a small network
		await using var network = await KademliaTestNetwork.Create(6, TestSettings);
		var key = KademliaID.Random();
		await network[2].Store(key, [9]);

		// A node whose identifier differs from the key only in its last bit joins
		var newcomer = new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0), key ^ default(KademliaID).WithBitSet(KademliaID.BitLength - 1), TestSettings,
			new KademliaMemoryStorage(), new KademliaMemoryStorage(), new KademliaMemoryStorage(), new NoOpLogger(), Scheduler.Asynchronous, TimeProvider.System);
		await network.Join(newcomer);
		Assert.That(() => newcomer.ReplicaStorage.TryGet(key, out _), Is.True.After(5000, 10));
	}

	/// <summary>Lookups pass over nodes that stopped answering.</summary>
	[Test]
	public async Task LookupsPassOverUnresponsiveNodes() {
		// Three of eight nodes go away without notice
		await using var network = await KademliaTestNetwork.Create(8, TestSettings);
		foreach (var node in network.Nodes.Skip(5))
			await node.DisposeAsync();

		// A pair published afterwards reaches every node still running
		var storers = await network[1].Store(KademliaID.Random(), [1]);
		Assert.That(storers.Select(x => x.ID), Is.EquivalentTo(network.Nodes.Take(5).Where(x => x != network[1]).Select(x => x.ID)));
	}

	/// <summary>A node leaves a contact whose last request failed out of its answers, so a lookup by another node never reaches that contact.</summary>
	[Test]
	public async Task AnswersLeaveOutAContactWhoseLastRequestFailed() {
		// Three nodes, of which the first two saw a request to the third fail, and a probe that knows only the first
		await using var network = await KademliaTestNetwork.Create(3, TestSettings);
		var (first, second, third) = (network[0], network[1], network[2]);
		first.RoutingTable.RecordFailure(third.ID);
		second.RoutingTable.RecordFailure(third.ID);
		await using var probe = new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0), TestSettings);
		probe.Start();
		await probe.Ping(first.LocalEndpoint);

		// The probe's lookup of the third node's identifier hears only of the first two, and the third never hears from the probe
		Assert.That(await probe.FindNode(third.ID), Is.EquivalentTo(new[] { first.Contact, second.Contact }));
		Assert.That(third.RoutingTable.GetClosestContacts(probe.ID, 10), Does.Not.Contain(probe.Contact));
	}

	/// <summary>A node declines a pair whose value exceeds its limit, and still answers.</summary>
	[Test]
	public async Task NodeDeclinesAValueAboveItsLimit() {
		// The second node accepts at most ten bytes
		await using var network = new KademliaTestNetwork();
		await network.Join(new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0), TestSettings));
		var strict = await network.Join(new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0), TestSettings with { MaxValueLength = 10 }));

		// Only the first node stores a hundred bytes
		var storers = await network[0].Store(KademliaID.Random(), new byte[100]);
		Assert.That(storers, Is.Empty);
		Assert.That(strict.ReplicaStorage.Count, Is.Zero);
		Assert.That(await network[0].Ping(strict.LocalEndpoint), Is.EqualTo(strict.Contact));
	}

	/// <summary>A replica lost at one node returns when another holder republishes it an hour later, with what remains of its lifetime.</summary>
	[Test]
	public async Task ReplicaRepublishRestoresALostCopy() {
		// Three nodes share a clock that the test moves
		var clock = new ManualTimeProvider();
		await using var network = await KademliaTestNetwork.Create(3, TestSettings, clock);
		var key = KademliaID.Random();
		await network[0].Store(key, [5]);
		Assert.That(network[1].ReplicaStorage.TryGet(key, out var lost), Is.True);
		Assert.That(network[1].ReplicaStorage.Remove(lost), Is.True);

		// An hour later the third node republishes its replica
		clock.Advance(TestSettings.RepublishInterval);
		await network[2].Republish();
		Assert.That(network[1].ReplicaStorage.TryGet(key, out var restored), Is.True);
		Assert.That(restored.ExpiresOn, Is.EqualTo(lost.ExpiresOn));
	}

	/// <summary>A STORE of the value a node holds keeps the later expiry, while a STORE of another value replaces the pair.</summary>
	[Test]
	public async Task StoreKeepsTheLaterExpiryOfTheSameValue() {
		// Three nodes share a clock that the test moves, and the second node's replica outlives the third node's
		var clock = new ManualTimeProvider();
		await using var network = await KademliaTestNetwork.Create(3, TestSettings, clock);
		var key = KademliaID.Random();
		await network[0].Store(key, [5]);
		Assert.That(network[1].ReplicaStorage.TryGet(key, out var replica), Is.True);
		var laterExpiry = replica.ExpiresOn + TimeSpan.FromHours(12);
		network[1].ReplicaStorage.Set(replica with { ExpiresOn = laterExpiry });

		// An hour later the third node republishes its replica, which the second node takes without shortening its own
		clock.Advance(TestSettings.RepublishInterval);
		await network[2].Republish();
		Assert.That(network[1].ReplicaStorage.TryGet(key, out var kept), Is.True);
		Assert.That(kept.ExpiresOn, Is.EqualTo(laterExpiry));
		Assert.That(kept.StoredOn, Is.EqualTo(clock.GetUtcNow().UtcDateTime));

		// A new value from the publisher replaces the pair with its own lifetime
		await network[0].Store(key, [6]);
		Assert.That(network[1].ReplicaStorage.TryGet(key, out var replaced), Is.True);
		Assert.That(replaced.Value, Is.EqualTo(new byte[] { 6 }));
		Assert.That(replaced.ExpiresOn, Is.EqualTo(clock.GetUtcNow().UtcDateTime + TestSettings.ValueLifetime));
	}

	/// <summary>A node keeps and serves the pairs it published after their lifetime, while the copies at other nodes expire.</summary>
	[Test]
	public async Task PublisherServesItsPairsPastTheirLifetime() {
		// A pair is published on a clock that the test moves
		var clock = new ManualTimeProvider();
		await using var network = await KademliaTestNetwork.Create(2, TestSettings, clock);
		var key = KademliaID.Random();
		await network[0].Store(key, [3]);

		// A lifetime later, with no republication, expiry removes the replica, and the publisher still answers for the pair
		clock.Advance(TestSettings.ValueLifetime);
		foreach (var node in network.Nodes)
			node.ExpireValues();
		Assert.That(network[1].ReplicaStorage.Count, Is.Zero);
		Assert.That(network[0].OriginatorStorage.TryGet(key, out _), Is.True);
		Assert.That(await network[1].FindValue(key), Is.EqualTo(new byte[] { 3 }));
	}

	/// <summary>
	/// Maintenance renews a node's own pairs before their copies expire, and removes the copies of a publisher that went away once their lifetime has
	/// ended.
	/// </summary>
	[Test]
	public async Task MaintenanceRenewsPublishedPairsAndExpiresAbandonedOnes() {
		// Three nodes run maintenance often on a clock that the test moves, and two of them publish a pair at the same moment
		var clock = new ManualTimeProvider();
		var settings = TestSettings with { MaintenanceInterval = TimeSpan.FromMilliseconds(50) };
		await using var network = await KademliaTestNetwork.Create(3, settings, clock);
		var keptKey = KademliaID.Random();
		var abandonedKey = KademliaID.Random();
		await network[0].Store(keptKey, [1]);
		await network[1].Store(abandonedKey, [2]);

		// The second publisher goes away, and once the originator republish interval has passed the first renews its pair at the third node
		await network[1].DisposeAsync();
		clock.Advance(settings.OriginatorRepublishInterval);
		var renewedExpiry = clock.GetUtcNow().UtcDateTime + settings.ValueLifetime;
		Assert.That(() => network[2].ReplicaStorage.TryGet(keptKey, out var copy) && copy.ExpiresOn == renewedExpiry, Is.True.After(10000, 20));

		// When the first lifetime ends, the abandoned pair goes from both remaining nodes and the renewed pair stays
		clock.Advance(settings.ValueLifetime - settings.OriginatorRepublishInterval);
		Assert.That(() => network[0].ReplicaStorage.TryGet(abandonedKey, out _) || network[2].ReplicaStorage.TryGet(abandonedKey, out _),
			Is.False.After(10000, 20));
		Assert.That(network[2].ReplicaStorage.TryGet(keptKey, out var kept), Is.True);
		Assert.That(kept.ExpiresOn, Is.EqualTo(renewedExpiry));
		Assert.That(await network[2].FindValue(keptKey), Is.EqualTo(new byte[] { 1 }));
	}

	/// <summary>A node refuses an answer that names more contacts than its own bucket capacity, which the nodes of one network share.</summary>
	[Test]
	public async Task AnswersWithMoreThanKContactsAreRefused() {
		// Six nodes with the default capacity, then a node whose capacity is four joins through the first
		await using var network = await KademliaTestNetwork.Create(6, TestSettings);
		var narrow = await network.Join(new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0), TestSettings with { BucketCapacity = 4, LookupParallelism = 2 }));

		// The first node answers with its five other contacts, which the narrow node refuses, while a node of the default capacity takes them
		Assert.That(await narrow.FindNode(KademliaID.Random()), Is.Empty);
		Assert.That(await network[1].FindNode(KademliaID.Random()), Is.Not.Empty);
	}

	/// <summary>A node keeps channels for at most its peer limit, and its sweep closes a channel that carried no valid message within the request timeout.</summary>
	[Test]
	public async Task ChannelsWithoutAValidMessageCloseAtTheNextSweep() {
		// A node with room for two peers sweeps often on a clock that the test moves, and a probe node asks it
		var clock = new ManualTimeProvider();
		var settings = TestSettings with { BucketCapacity = 2, LookupParallelism = 1, MaxPeers = 2, MaintenanceInterval = TimeSpan.FromMilliseconds(50) };
		await using var node = new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0), KademliaID.Random(), settings, new KademliaMemoryStorage(),
			new KademliaMemoryStorage(), new KademliaMemoryStorage(), new NoOpLogger(), Scheduler.Asynchronous, clock);
		await using var probe = new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0), TestSettings);
		node.Start();
		probe.Start();

		// Two sockets that send a byte each take both places, so the probe's ping is dropped
		using var first = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		using var second = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		await first.SendAsync(new byte[] { 1 }, node.LocalEndpoint);
		await second.SendAsync(new byte[] { 1 }, node.LocalEndpoint);
		Assert.That(async () => await probe.Ping(node.LocalEndpoint), Throws.InstanceOf<OperationCanceledException>());

		// Once the request timeout has passed on the node's clock, the next sweep closes both channels and the probe gets through
		clock.Advance(settings.RequestTimeout);
		var deadline = DateTime.UtcNow.AddSeconds(10);
		while (true) {
			try {
				Assert.That(await probe.Ping(node.LocalEndpoint), Is.EqualTo(node.Contact));
				break;
			} catch (OperationCanceledException) when (DateTime.UtcNow < deadline) {
				// A ping that reached the node before the sweep was dropped
			}
		}
	}
}
