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
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// Tests what a <see cref="KademliaNode"/> accepts as a value: the pairs its <see cref="IKademliaValueValidator"/> lets other nodes store at it, and
/// the values its lookups take from other nodes, which must pass the validator and stay within the node's value limit.
/// </summary>
[TestFixture]
public class KademliaValueValidatorTests {
	// How long a raw peer waits for a datagram it expects
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

	// Short timeouts keep failures quick on loopback, nodes on one host share an address, and maintenance stays out of the tests' way
	private static readonly KademliaSettings TestSettings = KademliaSettings.Default with {
		RequestTimeout = TimeSpan.FromMilliseconds(500),
		MaintenanceInterval = TimeSpan.FromMinutes(30),
		MaxPeersPerAddress = KademliaSettings.Default.MaxPeers
	};

	/// <summary>A node stores only the pairs its validator accepts, and answers a STORE it declines.</summary>
	[Test]
	public async Task NodeStoresOnlyThePairsItsValidatorAccepts() {
		// A node that takes a value only under the key it hashes to, and a raw peer that stores at it
		var validator = new KademliaContentAddressValidator();
		await using var node = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0)).WithSettings(TestSettings).WithValueValidator(validator).Build();
		node.Start();
		using var peer = new KademliaRawPeer(node.Protocol);
		byte[] value = [1, 2, 3];
		var key = KademliaID.FromKey(value);
		var otherKey = KademliaID.Random();

		// The value under another key is declined, as a replica and as a cached copy, and under its own key it is stored
		Assert.That(await peer.StoreAsync(node.LocalEndpoint, otherKey, value, false, Timeout), Is.False);
		Assert.That(await peer.StoreAsync(node.LocalEndpoint, otherKey, value, true, Timeout), Is.False);
		Assert.That(node.ReplicaStorage.Count + node.CacheStorage.Count, Is.Zero);
		Assert.That(await peer.StoreAsync(node.LocalEndpoint, key, value, false, Timeout), Is.True);
		Assert.That(node.ReplicaStorage.TryGet(key, out var held), Is.True);
		Assert.That(held.Value, Is.EqualTo(value));

		// The validator was asked about each STORE, with the peer as its sender
		var asked = validator.Stores.ToArray();
		Assert.That(asked.Select(x => (x.Sender, x.Key, x.IsCached)),
			Is.EqualTo(new[] { (peer.Contact, otherKey, false), (peer.Contact, otherKey, true), (peer.Contact, key, false) }));
		Assert.That(asked.Select(x => x.Value), Is.All.EqualTo(value));
	}

	/// <summary>A validator that throws declines the STORE, which the node still answers.</summary>
	[Test]
	public async Task ValidatorThatThrowsDeclinesTheStore() {
		// A node whose validator fails, and a raw peer that stores a pair the validator would accept
		var validator = new KademliaContentAddressValidator { Throws = true };
		await using var node = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0)).WithSettings(TestSettings).WithValueValidator(validator).Build();
		node.Start();
		using var peer = new KademliaRawPeer(node.Protocol);
		byte[] value = [1, 2, 3];

		// The node answers that it did not store the pair, and stores it once the validator works
		Assert.That(await peer.StoreAsync(node.LocalEndpoint, KademliaID.FromKey(value), value, false, Timeout), Is.False);
		Assert.That(node.ReplicaStorage.Count, Is.Zero);
		validator.Throws = false;
		Assert.That(await peer.StoreAsync(node.LocalEndpoint, KademliaID.FromKey(value), value, false, Timeout), Is.True);
	}

	/// <summary>
	/// A value lookup passes over a value its validator refuses, counts it against the node that returned it and takes the value another node
	/// returns.
	/// </summary>
	[Test]
	public async Task LookupPassesOverAValueItsValidatorRefuses() {
		// Three nodes that know each other, of which the first checks values against their keys
		var validator = new KademliaContentAddressValidator();
		await using var network = new KademliaTestNetwork();
		var builder = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0)).WithSettings(TestSettings).WithValueValidator(validator);
		var seeker = await network.JoinAsync(builder.Build());
		await network.AddAsync(2, TestSettings);
		var (forger, holder) = (network[1], network[2]);
		Assert.That(() => seeker.RoutingTable.Count, Is.EqualTo(2).After(5000, 10));

		// The second node holds another value under the key, which the lookup refuses, so it finds nothing and caches nothing
		byte[] value = [1, 2, 3];
		var key = KademliaID.FromKey(value);
		var now = DateTime.UtcNow;
		forger.ReplicaStorage.Set(new KademliaStoredValue(key, [6, 6, 6], now, now + TimeSpan.FromHours(1)));
		Assert.That(await seeker.FindValueAsync(key), Is.Null);
		Assert.That(validator.FoundValues.ToArray().Select(x => (x.Source, x.Key)), Is.EqualTo(new[] { (forger.Contact, key) }));
		Assert.That(holder.CacheStorage.Count, Is.Zero);
		Assert.That(seeker.RoutingTable.GetClosestAnsweringContacts(key, 5), Is.EqualTo(new[] { holder.Contact }));

		// Once the third node holds the genuine value, the lookup returns it whichever node answers first
		holder.ReplicaStorage.Set(new KademliaStoredValue(key, value, now, now + TimeSpan.FromHours(1)));
		Assert.That(await seeker.FindValueAsync(key), Is.EqualTo(value));
	}

	/// <summary>A value lookup passes over a value its validator fails on, as it does over one the validator refuses.</summary>
	[Test]
	public async Task LookupPassesOverAValueItsValidatorFailsOn() {
		// Two nodes that know each other, of which the first has a validator that throws
		var validator = new KademliaContentAddressValidator { Throws = true };
		await using var network = new KademliaTestNetwork();
		var builder = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0)).WithSettings(TestSettings).WithValueValidator(validator);
		var seeker = await network.JoinAsync(builder.Build());
		await network.AddAsync(1, TestSettings);
		Assert.That(() => seeker.RoutingTable.Count, Is.EqualTo(1).After(5000, 10));

		// The second node holds a value the validator would accept, which the lookup returns only once the validator works
		byte[] value = [1, 2, 3];
		var key = KademliaID.FromKey(value);
		var now = DateTime.UtcNow;
		network[1].ReplicaStorage.Set(new KademliaStoredValue(key, value, now, now + TimeSpan.FromHours(1)));
		Assert.That(await seeker.FindValueAsync(key), Is.Null);
		validator.Throws = false;
		Assert.That(await seeker.FindValueAsync(key), Is.EqualTo(value));
	}

	/// <summary>A value lookup passes over a value longer than the node's limit, with or without a validator.</summary>
	[Test]
	public async Task LookupPassesOverAValueBeyondItsLimit() {
		// Of two nodes that know each other, the first takes values of at most ten bytes and the second holds a hundred under a key
		await using var network = new KademliaTestNetwork();
		var seeker = await network.JoinAsync(new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0))
			.WithSettings(TestSettings with { MaxValueLength = 10 })
			.Build());
		await network.AddAsync(1, TestSettings);
		Assert.That(() => seeker.RoutingTable.Count, Is.EqualTo(1).After(5000, 10));
		var key = KademliaID.Random();
		var now = DateTime.UtcNow;
		network[1].ReplicaStorage.Set(new KademliaStoredValue(key, new byte[100], now, now + TimeSpan.FromHours(1)));

		// The lookup takes nothing, counts the answer against its sender and takes a value within the limit
		Assert.That(await seeker.FindValueAsync(key), Is.Null);
		Assert.That(seeker.RoutingTable.GetClosestAnsweringContacts(key, 5), Is.Empty);
		network[1].ReplicaStorage.Set(new KademliaStoredValue(key, new byte[10], now, now + TimeSpan.FromHours(1)));
		Assert.That(await seeker.FindValueAsync(key), Is.EqualTo(new byte[10]));
	}
}
