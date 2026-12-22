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
/// Simulates networks of 64 to 128 <see cref="KademliaNode"/> on loopback and checks the protocol's guarantees against a sort of the whole network:
/// lookups that find the k closest nodes, pairs held by their k closest nodes and found from every node, and pairs that outlive the nodes that held
/// them. Each test seeds its identifiers, so its network is the same every run.
/// </summary>
[TestFixture]
public class KademliaNetworkSimulationTests {
	// Buckets of eight leave each node knowing a small part of the network, short timeouts keep stopped nodes from slowing lookups, and maintenance
	// stays out of the tests' way
	private const int K = 8;
	private static readonly KademliaSettings SimulationSettings = KademliaSettings.Default with {
		BucketCapacity = K,
		LookupParallelism = 3,
		RequestTimeout = TimeSpan.FromMilliseconds(300),
		MaintenanceInterval = TimeSpan.FromMinutes(30)
	};

	/// <summary>In a network of 128 nodes, a node lookup from any node finds exactly the k nodes closest to its target in the whole network.</summary>
	[Test]
	public async Task NodeLookupsFindTheKClosestNodesOfTheWholeNetwork() {
		// 128 nodes join one after another
		var random = new Random(1);
		await using var network = await KademliaTestNetwork.Create(128, SimulationSettings, random: random);

		// Thirty-two lookups of random targets from random nodes run at once
		var lookups = Enumerable.Range(0, 32).Select(_ => (Asker: network[random.Next(128)], Target: KademliaTestNetwork.NewID(random))).ToArray();
		var found = await Task.WhenAll(lookups.Select(x => x.Asker.FindNode(x.Target)));

		// Each finds the nodes a sort of the whole network finds, other than the node that asked
		for (var index = 0; index < lookups.Length; index++) {
			var (asker, target) = lookups[index];
			Assert.That(found[index], Is.EquivalentTo(network.Closest(target, K, asker)), $"Lookup {index} of {target} from {asker.ID}");
		}
	}

	/// <summary>
	/// In a network of 128 nodes, each published pair is held by exactly the k nodes closest to its key, every node finds the pairs it asks for, and a
	/// key never published is found nowhere.
	/// </summary>
	[Test]
	public async Task PairsReachTheirKClosestNodesAndEveryNodeFindsThem() {
		// Thirty-two random nodes publish a pair each, all at once
		var random = new Random(2);
		await using var network = await KademliaTestNetwork.Create(128, SimulationSettings, random: random);
		var pairs = Enumerable.Range(0, 32)
			.Select(index => (Publisher: network[random.Next(128)], Key: KademliaTestNetwork.NewID(random), Value: BitConverter.GetBytes(index)))
			.ToArray();
		var storers = await Task.WhenAll(pairs.Select(x => x.Publisher.Store(x.Key, x.Value)));

		// The storers and the holders of each pair are the k nodes closest to its key, other than its publisher
		for (var index = 0; index < pairs.Length; index++) {
			var (publisher, key, _) = pairs[index];
			var expected = network.Closest(key, K, publisher);
			Assert.That(storers[index], Is.EquivalentTo(expected), $"Storers of pair {index}");
			Assert.That(network.Nodes.Where(x => x.ReplicaStorage.TryGet(key, out _)).Select(x => x.Contact), Is.EquivalentTo(expected), $"Holders of pair {index}");
		}

		// Every node looks up four pairs, one after another, while all nodes look up at once
		var asks = network.Nodes.Select(node => (Node: node, Pairs: Enumerable.Range(0, 4).Select(_ => pairs[random.Next(pairs.Length)]).ToArray())).ToArray();
		await Task.WhenAll(asks.Select(async ask => {
			foreach (var pair in ask.Pairs)
				Assert.That(await ask.Node.FindValue(pair.Key), Is.EqualTo(pair.Value), $"Node {ask.Node.ID} looking up {pair.Key}");
		}));

		// Sixteen nodes look up a key that nobody published
		var missing = KademliaTestNetwork.NewID(random);
		var misses = await Task.WhenAll(network.Nodes.Take(16).Select(x => x.FindValue(missing)));
		Assert.That(misses, Is.All.Null);
	}

	/// <summary>
	/// In a network of 96 nodes, every pair is still found from every running node after a quarter of the nodes stop without notice, as lookups pass
	/// over the stopped nodes to the holders that remain.
	/// </summary>
	[Test]
	public async Task PairsStayFindableAfterAQuarterOfTheNodesStop() {
		// Twenty-four pairs are published
		var random = new Random(3);
		await using var network = await KademliaTestNetwork.Create(96, SimulationSettings, random: random);
		var pairs = Enumerable.Range(0, 24).Select(index => (Key: KademliaTestNetwork.NewID(random), Value: BitConverter.GetBytes(index))).ToArray();
		await Task.WhenAll(pairs.Select(x => network[random.Next(96)].Store(x.Key, x.Value)));

		// Twenty-four random nodes stop, publishers and holders among them
		foreach (var node in network.Nodes.OrderBy(_ => random.Next()).Take(24).ToArray())
			await network.Stop(node);

		// Every running node looks up three pairs, one after another, while all running nodes look up at once
		var asks = network.Running.Select(node => (Node: node, Pairs: Enumerable.Range(0, 3).Select(_ => pairs[random.Next(pairs.Length)]).ToArray())).ToArray();
		Assert.That(asks, Has.Length.EqualTo(72));
		await Task.WhenAll(asks.Select(async ask => {
			foreach (var pair in ask.Pairs)
				Assert.That(await ask.Node.FindValue(pair.Key), Is.EqualTo(pair.Value), $"Node {ask.Node.ID} looking up {pair.Key}");
		}));
	}

	/// <summary>
	/// In a network of 64 nodes, republication restores lost copies: after half of each pair's holders lose their copy, an hour later every pair is
	/// held again by each of the k nodes closest to its key.
	/// </summary>
	[Test]
	public async Task RepublishRestoresLostCopiesAtTheKClosestNodes() {
		// Sixteen pairs are published on a clock that the test moves
		var random = new Random(4);
		var clock = new ManualTimeProvider();
		await using var network = await KademliaTestNetwork.Create(64, SimulationSettings, clock, random);
		var pairs = Enumerable.Range(0, 16).Select(index => (Key: KademliaTestNetwork.NewID(random), Value: BitConverter.GetBytes(index))).ToArray();
		foreach (var (key, value) in pairs)
			await network[random.Next(64)].Store(key, value);

		// Half of each pair's holders lose their copy
		foreach (var (key, _) in pairs) {
			var losers = network.Nodes.Where(x => x.ReplicaStorage.TryGet(key, out _)).OrderBy(_ => random.Next()).Take(K / 2).ToArray();
			Assert.That(losers, Has.Length.EqualTo(K / 2));
			foreach (var loser in losers) {
				Assert.That(loser.ReplicaStorage.TryGet(key, out var copy), Is.True);
				Assert.That(loser.ReplicaStorage.Remove(copy), Is.True);
			}
		}

		// An hour later every node republishes the replicas due
		clock.Advance(SimulationSettings.RepublishInterval);
		foreach (var node in network.Nodes)
			await node.Republish();

		// Each of the k nodes closest to a key holds its pair again
		foreach (var (key, _) in pairs)
			foreach (var contact in network.Closest(key, K))
				Assert.That(Holds(network, contact, key), Is.True, $"{contact.ID} holding {key}");
	}

	/// <summary>
	/// In a network of 64 nodes, the copies that stopped nodes took with them return at the next republication: after a quarter of the nodes stop, an
	/// hour later every pair is held by each of the k running nodes closest to its key.
	/// </summary>
	[Test]
	public async Task RepublishRestoresThePairsAtTheKClosestRunningNodesAfterNodesStop() {
		// Sixteen pairs are published on a clock that the test moves
		var random = new Random(4);
		var clock = new ManualTimeProvider();
		await using var network = await KademliaTestNetwork.Create(64, SimulationSettings, clock, random);
		var pairs = Enumerable.Range(0, 16).Select(index => (Key: KademliaTestNetwork.NewID(random), Value: BitConverter.GetBytes(index))).ToArray();
		foreach (var (key, value) in pairs)
			await network[random.Next(64)].Store(key, value);

		// Sixteen random nodes stop, which leaves some pairs without all of their k closest running nodes holding them
		foreach (var node in network.Nodes.OrderBy(_ => random.Next()).Take(16).ToArray())
			await network.Stop(node);
		Assert.That(pairs.Count(pair => network.Closest(pair.Key, K).Any(contact => !Holds(network, contact, pair.Key))), Is.Positive);

		// An hour later every running node does what its maintenance does, refreshing its idle buckets at the same time as the others, which shows it
		// the nodes that stopped, and then republishing the replicas due
		clock.Advance(SimulationSettings.RepublishInterval);
		await Task.WhenAll(network.Running.Select(x => x.RefreshBuckets(SimulationSettings.BucketRefreshInterval)));
		foreach (var node in network.Running)
			await node.Republish();

		// Each of the k running nodes closest to a key now holds its pair
		foreach (var (key, _) in pairs)
			foreach (var contact in network.Closest(key, K))
				Assert.That(Holds(network, contact, key), Is.True, $"{contact.ID} holding {key}");
	}

	/// <summary>
	/// Sixty-four nodes that join a network of 64 after its pairs were published find every pair, and a pair one of them publishes reaches the k
	/// nodes closest to its key in the grown network.
	/// </summary>
	[Test]
	public async Task NodesThatJoinLaterFindEveryPairAndStoreAcrossTheGrownNetwork() {
		// Sixty-four nodes publish sixteen pairs before as many nodes again join
		var random = new Random(5);
		await using var network = await KademliaTestNetwork.Create(64, SimulationSettings, random: random);
		var pairs = Enumerable.Range(0, 16).Select(index => (Key: KademliaTestNetwork.NewID(random), Value: BitConverter.GetBytes(index))).ToArray();
		await Task.WhenAll(pairs.Select(x => network[random.Next(64)].Store(x.Key, x.Value)));
		await network.Add(64, SimulationSettings, random: random);
		var newcomers = network.Nodes.Skip(64).ToArray();

		// Every newcomer finds every pair, while all newcomers look up at once
		await Task.WhenAll(newcomers.Select(async node => {
			foreach (var (key, value) in pairs)
				Assert.That(await node.FindValue(key), Is.EqualTo(value), $"Newcomer {node.ID} looking up {key}");
		}));

		// A pair a newcomer publishes reaches the k closest nodes of all 128
		var publisher = newcomers[random.Next(newcomers.Length)];
		var newKey = KademliaTestNetwork.NewID(random);
		Assert.That(await publisher.Store(newKey, [1, 2, 3]), Is.EquivalentTo(network.Closest(newKey, K, publisher)));
	}

	// Whether the running node of a contact holds the pair of a key, as a replica or as its own
	private static bool Holds(KademliaTestNetwork network, KademliaContact contact, KademliaID key) {
		// The contact names the node by its identifier
		var node = network.Running.Single(x => x.ID == contact.ID);
		return node.ReplicaStorage.TryGet(key, out _) || node.OriginatorStorage.TryGet(key, out _);
	}
}
