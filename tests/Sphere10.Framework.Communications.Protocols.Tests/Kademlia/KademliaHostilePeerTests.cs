// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// Tests how a <see cref="KademliaNode"/> treats peers that flood it, forge their source or identity, stall it or keep what it gives them: its channel
/// and storage limits, the token that proves a requester's endpoint, admission only after an answer, and its maintenance and channel sweep.
/// </summary>
[TestFixture]
public class KademliaHostilePeerTests {
	// How long a raw peer waits for a datagram it expects
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

	// Short timeouts keep failures quick on loopback, nodes on one host share an address, and maintenance stays out of the tests' way unless a test
	// asks for it
	private static readonly KademliaSettings TestSettings = KademliaSettings.Default with {
		RequestTimeout = TimeSpan.FromMilliseconds(500),
		MaintenanceInterval = TimeSpan.FromMinutes(30),
		MaxPeersPerAddress = KademliaSettings.Default.MaxPeers
	};

	/// <summary>An envelope without a message keeps its channel open no longer than the request timeout.</summary>
	[Test]
	public async Task EmptyEnvelopesKeepNoChannelOpen() {
		// A node with room for two peers on a clock that the test moves, and a probe node
		var clock = new ManualTimeProvider();
		var settings = TestSettings with { BucketCapacity = 2, LookupParallelism = 1, MaxPeers = 2, MaxPeersPerAddress = 2 };
		await using var node = StartNode(settings, clock);
		await using var probe = StartNode(TestSettings);

		// Two raw peers send an envelope without a message, which takes both places, so the probe's ping is dropped
		using var first = new KademliaRawPeer(node.Protocol);
		using var second = new KademliaRawPeer(node.Protocol);
		await first.SendAsync(node.LocalEndpoint, ProtocolDispatchType.Command, 1, null);
		await second.SendAsync(node.LocalEndpoint, ProtocolDispatchType.Command, 1, null);
		Assert.That(async () => await probe.PingAsync(node.LocalEndpoint), Throws.InstanceOf<OperationCanceledException>());

		// Once the request timeout has passed, a sweep closes both channels and the probe gets through
		clock.Advance(settings.RequestTimeout);
		await node.CloseIdleChannelsAsync();
		Assert.That(await probe.PingAsync(node.LocalEndpoint), Is.EqualTo(node.Contact));
	}

	/// <summary>A request to a peer that never answers keeps the peer's channel open only for the request timeout.</summary>
	[Test]
	public async Task RequestsToSilentPeersKeepTheirChannelsOnlyForTheRequestTimeout() {
		// A node with room for two peers on a clock that the test moves, a probe node and two sockets that never answer
		var clock = new ManualTimeProvider();
		var settings = TestSettings with { BucketCapacity = 2, LookupParallelism = 1, MaxPeers = 2, MaxPeersPerAddress = 2 };
		await using var node = StartNode(settings, clock);
		await using var probe = StartNode(TestSettings);
		using var first = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		using var second = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));

		// The node's pings of the silent sockets take both places, so the probe's ping is dropped
		foreach (var silent in new[] { first, second })
			Assert.That(async () => await node.PingAsync((IPEndPoint)silent.Client.LocalEndPoint), Throws.InstanceOf<OperationCanceledException>());
		Assert.That(async () => await probe.PingAsync(node.LocalEndpoint), Throws.InstanceOf<OperationCanceledException>());

		// Once the request timeout has passed, a sweep closes both channels and the probe gets through
		clock.Advance(settings.RequestTimeout);
		await node.CloseIdleChannelsAsync();
		Assert.That(await probe.PingAsync(node.LocalEndpoint), Is.EqualTo(node.Contact));
	}

	/// <summary>A node keeps channels for at most its limit of peers at one address, and peers at another address still get through.</summary>
	[Test]
	public async Task PeerLimitPerAddressDropsNewPeersOfThatAddress() {
		// A node with room for one peer per address, a probe node at its address and one at another loopback address
		await using var node = StartNode(TestSettings with { MaxPeersPerAddress = 1 });
		await using var sameAddress = StartNode(TestSettings);
		await using var otherAddress = StartNode(TestSettings, address: IPAddress.Parse("127.0.0.2"));

		// A socket that sends a byte takes the place of its address, so only the probe at the other address gets through
		using var squatter = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		await squatter.SendAsync(new byte[] { 1 }, node.LocalEndpoint);
		Assert.That(async () => await sameAddress.PingAsync(node.LocalEndpoint), Throws.InstanceOf<OperationCanceledException>());
		Assert.That(await otherAddress.PingAsync(node.LocalEndpoint), Is.EqualTo(node.Contact));
	}

	/// <summary>A STORE needs the token the node gave the endpoint it comes from, and a pair stored with it counts against that endpoint's address.</summary>
	[Test]
	public async Task StoreNeedsTheTokenOfItsEndpoint() {
		// A raw peer stores without a token, which the node refuses while giving it one
		await using var node = StartNode(TestSettings);
		using var peer = new KademliaRawPeer(node.Protocol);
		var key = KademliaID.Random();
		var (refused, _, _) = await peer.RequestAsync<KademliaStoreResponse>(node.LocalEndpoint, Store(peer, key, [1, 2, 3], []), Timeout);
		Assert.That(refused.Withheld, Is.True);
		Assert.That(refused.Stored, Is.False);
		Assert.That(refused.Token, Is.Not.Empty);
		Assert.That(node.ReplicaStorage.Count, Is.Zero);

		// The token from another endpoint proves nothing
		using var other = new KademliaRawPeer(node.Protocol);
		var (stolen, _, _) = await other.RequestAsync<KademliaStoreResponse>(node.LocalEndpoint, Store(other, key, [1, 2, 3], refused.Token), Timeout);
		Assert.That(stolen.Withheld, Is.True);
		Assert.That(node.ReplicaStorage.Count, Is.Zero);

		// With its own token the peer's pair is stored, against its address
		var (accepted, _, _) = await peer.RequestAsync<KademliaStoreResponse>(node.LocalEndpoint, Store(peer, key, [1, 2, 3], refused.Token), Timeout);
		Assert.That(accepted.Stored, Is.True);
		Assert.That(node.ReplicaStorage.TryGet(key, out var held), Is.True);
		Assert.That(held.Source, Is.EqualTo(IPAddress.Loopback));
	}

	/// <summary>
	/// A node stores pairs within its limits of pairs and bytes in each storage and for each source address, and a copy of a value it holds or a
	/// replacement within the limits is still taken.
	/// </summary>
	[Test]
	public async Task StoredPairsStayWithinTheLimits() {
		// A node that holds three pairs of a hundred bytes in all, of which one address may store two pairs of sixty bytes, and peers at two addresses
		var settings = TestSettings with { MaxStoredPairs = 3, MaxStoredBytes = 100, MaxStoredPairsPerSource = 2, MaxStoredBytesPerSource = 60 };
		await using var node = StartNode(settings);
		using var first = new KademliaRawPeer(node.Protocol);
		using var second = new KademliaRawPeer(node.Protocol, IPAddress.Parse("127.0.0.2"));
		var keys = new[] { KademliaID.Random(), KademliaID.Random(), KademliaID.Random(), KademliaID.Random(), KademliaID.Random() };

		// The first address fills its share, beyond which neither another byte nor another pair fits, while a copy of a held value does
		Assert.That(await StoreFromAsync(first, node, keys[0], 30), Is.True);
		Assert.That(await StoreFromAsync(first, node, keys[1], 40), Is.False);
		Assert.That(await StoreFromAsync(first, node, keys[1], 30), Is.True);
		Assert.That(await StoreFromAsync(first, node, keys[2], 1), Is.False);
		Assert.That(await StoreFromAsync(first, node, keys[0], 30), Is.True);

		// The second address fills what remains of the storage, beyond which neither another byte nor another pair fits
		Assert.That(await StoreFromAsync(second, node, keys[2], 50), Is.False);
		Assert.That(await StoreFromAsync(second, node, keys[2], 40), Is.True);
		Assert.That(await StoreFromAsync(second, node, keys[3], 1), Is.False);
		Assert.That(node.ReplicaStorage.Usage, Is.EqualTo(new KademliaStorageUsage(3, 100)));
		Assert.That(node.ReplicaStorage.GetUsage(IPAddress.Loopback), Is.EqualTo(new KademliaStorageUsage(2, 60)));
		Assert.That(node.ReplicaStorage.GetUsage(IPAddress.Parse("127.0.0.2")), Is.EqualTo(new KademliaStorageUsage(1, 40)));

		// A shorter value replaces a pair of the first address and frees its bytes
		Assert.That(await StoreFromAsync(first, node, keys[0], 20), Is.True);
		Assert.That(node.ReplicaStorage.Usage, Is.EqualTo(new KademliaStorageUsage(3, 90)));
		Assert.That(node.ReplicaStorage.GetUsage(IPAddress.Loopback), Is.EqualTo(new KademliaStorageUsage(2, 50)));
	}

	/// <summary>
	/// A FIND_VALUE or FIND_NODE that proves nothing gets a token alone, in an answer no longer than the request and the token, and the same request with
	/// the token gets the full answer.
	/// </summary>
	[Test]
	public async Task UnprovenFindsGetOnlyAToken() {
		// The first of three nodes publishes a pair of a thousand bytes, and a raw peer asks it without a token
		await using var network = await KademliaTestNetwork.CreateAsync(3, TestSettings);
		var node = network[0];
		var key = KademliaID.Random();
		await node.StoreAsync(key, new byte[1000]);
		using var peer = new KademliaRawPeer(node.Protocol);
		var (withheldValue, valueRequestLength, valueResponseLength) =
			await peer.RequestAsync<KademliaFindValueResponse>(node.LocalEndpoint, FindValue(peer, key, []), Timeout);
		var (withheldNodes, nodeRequestLength, nodeResponseLength) =
			await peer.RequestAsync<KademliaFindNodeResponse>(node.LocalEndpoint, FindNode(peer, key, []), Timeout);

		// Both answers hold only the token, and neither is longer than its request and a token
		Assert.That(withheldValue.Withheld, Is.True);
		Assert.That(withheldValue.Value, Is.Null);
		Assert.That(withheldValue.Contacts, Is.Empty);
		Assert.That(valueResponseLength, Is.LessThanOrEqualTo(valueRequestLength + KademliaMessage.MaxTokenLength));
		Assert.That(withheldNodes.Withheld, Is.True);
		Assert.That(withheldNodes.Contacts, Is.Empty);
		Assert.That(nodeResponseLength, Is.LessThanOrEqualTo(nodeRequestLength + KademliaMessage.MaxTokenLength));

		// With the token, the value and the other nodes come back
		var (value, _, _) = await peer.RequestAsync<KademliaFindValueResponse>(node.LocalEndpoint, FindValue(peer, key, withheldValue.Token), Timeout);
		var (nodes, _, _) = await peer.RequestAsync<KademliaFindNodeResponse>(node.LocalEndpoint, FindNode(peer, key, withheldNodes.Token), Timeout);
		Assert.That(value.Value, Is.EqualTo(new byte[1000]));
		Assert.That(nodes.Contacts, Is.EquivalentTo(new[] { network[1].Contact, network[2].Contact }));
	}

	/// <summary>
	/// A peer that only sent a request stays out of the routing table and receives no pairs, while the node pings it, and once the peer answers it joins
	/// the table and receives the pairs it is closest to.
	/// </summary>
	[Test]
	public async Task ContactJoinsTheTableOnlyOnceItAnswers() {
		// A node alone holds a pair it would hand to any first contact, and a raw peer pings it
		await using var node = StartNode(TestSettings);
		await node.StoreAsync(KademliaID.Random(), new byte[1000]);
		using var peer = new KademliaRawPeer(node.Protocol);
		await peer.RequestAsync<KademliaPingResponse>(node.LocalEndpoint, Ping(peer), Timeout);

		// The node pings the peer back, hands nothing over and keeps the peer out of its table
		var check = await peer.ReceiveAsync(Timeout);
		Assert.That(check?.Message, Is.InstanceOf<KademliaPingRequest>());
		Assert.That(await peer.ReceiveAsync(TimeSpan.FromMilliseconds(300)), Is.Null);
		Assert.That(node.RoutingTable.Count, Is.Zero);

		// Once the peer answers, it joins the table and receives the pair
		await peer.AnswerAsync(check, new KademliaPingResponse { SenderID = peer.ID, RandomID = check.Message.RandomID });
		Assert.That(() => node.RoutingTable.GetClosestContacts(peer.ID, 5), Is.EqualTo(new[] { peer.Contact }).After(5000, 10));
		Assert.That((await peer.ReceiveAsync(Timeout))?.Message, Is.InstanceOf<KademliaStoreRequest>());
	}

	/// <summary>A peer that claims another node's identifier first does not keep that node out of the table.</summary>
	[Test]
	public async Task ForgedClaimDoesNotLockOutTheGenuineNode() {
		// A raw peer pings the node in the name of a node the node does not know yet, and never answers the node's ping
		await using var node = StartNode(TestSettings);
		await using var genuine = StartNode(TestSettings);
		using var forger = new KademliaRawPeer(node.Protocol) { ID = genuine.ID };
		await forger.RequestAsync<KademliaPingResponse>(node.LocalEndpoint, Ping(forger), Timeout);

		// The genuine node then pings, and the node holds it at its own endpoint
		Assert.That(await genuine.PingAsync(node.LocalEndpoint), Is.EqualTo(node.Contact));
		Assert.That(() => node.RoutingTable.GetClosestContacts(genuine.ID, 5), Is.EqualTo(new[] { genuine.Contact }).After(5000, 10));
	}

	/// <summary>A node that comes back at another endpoint takes its identifier's place once a request to its old endpoint has failed.</summary>
	[Test]
	public async Task NodeAtANewEndpointTakesOverItsIdentifier() {
		// Of two nodes the second stops, and the first's next lookup finds it silent
		await using var network = await KademliaTestNetwork.CreateAsync(2, TestSettings);
		var (node, moved) = (network[0], network[1]);
		await network.StopAsync(moved);
		await node.FindNodeAsync(KademliaID.Random());

		// The same identifier joins from a new endpoint, and once it has answered the node holds it there
		var returned = await network.JoinAsync(new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0)).WithID(moved.ID).WithSettings(TestSettings).Build());
		Assert.That(() => node.RoutingTable.GetClosestContacts(moved.ID, 5), Is.EqualTo(new[] { returned.Contact }).After(5000, 10));
	}

	/// <summary>A sweep never closes a channel that carries a request of the node, however long ago its deadline passed.</summary>
	[Test]
	public async Task SweepNeverClosesAChannelUnderARequest() {
		// A node on a clock that the test moves pings a raw peer that has not answered yet
		var clock = new ManualTimeProvider();
		var settings = TestSettings with { RequestTimeout = TimeSpan.FromSeconds(3) };
		await using var node = StartNode(settings, clock);
		using var slow = new KademliaRawPeer(node.Protocol);
		var ping = node.PingAsync(slow.LocalEndpoint);
		var request = await slow.ReceiveAsync(Timeout);
		Assert.That(request?.Message, Is.InstanceOf<KademliaPingRequest>());

		// The channel's idle timeout passes and a sweep runs while the request waits, and the late answer still reaches it
		clock.Advance(settings.ChannelIdleTimeout);
		await node.CloseIdleChannelsAsync();
		await slow.AnswerAsync(request, new KademliaPingResponse { SenderID = slow.ID, RandomID = request.Message.RandomID });
		Assert.That(await ping, Is.EqualTo(slow.Contact));
	}

	/// <summary>Maintenance removes expired copies while a refresh of its previous run still waits for a silent contact.</summary>
	[Test]
	public async Task SlowRefreshDoesNotHoldUpExpiry() {
		// A node that runs maintenance often on a clock that the test moves knows only a contact that never answers
		var clock = new ManualTimeProvider();
		var settings = TestSettings with { RequestTimeout = TimeSpan.FromSeconds(3), MaintenanceInterval = TimeSpan.FromMilliseconds(100) };
		await using var node = StartNode(settings, clock);
		using var silent = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		Assert.That(node.RoutingTable.Add(new KademliaContact(KademliaID.Random(), (IPEndPoint)silent.Client.LocalEndPoint), true, out _),
			Is.EqualTo(KademliaContactAdmission.Added));

		// Once the bucket refresh interval has passed, maintenance starts a refresh whose lookup waits the request timeout for the contact
		clock.Advance(settings.BucketRefreshInterval);
		await Task.Delay(500);

		// A cached copy that expires meanwhile is removed at the next maintenance tick
		var now = clock.GetUtcNow().UtcDateTime;
		node.CacheStorage.Set(new KademliaStoredValue(KademliaID.Random(), [1], now, now + TimeSpan.FromMinutes(1)));
		clock.Advance(TimeSpan.FromMinutes(2));
		Assert.That(() => node.CacheStorage.Count, Is.Zero.After(1500, 20));
	}

	/// <summary>An answer that admits a contact reaches its caller while the scan for the pairs to hand that contact is still held up.</summary>
	[Test]
	public async Task HandOverScanDoesNotHoldUpTheAnswerThatAdmitsAContact() {
		// A node whose own pairs are behind a gate, which the test closes, pings a raw peer
		var pairs = new KademliaGatedStorage();
		await using var node = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0)).WithSettings(TestSettings).WithOriginatorStorage(pairs).Build();
		node.Start();
		using var peer = new KademliaRawPeer(node.Protocol);
		pairs.Hold();
		try {
			// The peer's answer admits it as a contact, which makes the node look through its pairs
			var ping = node.PingAsync(peer.LocalEndpoint);
			var request = await peer.ReceiveAsync(Timeout);
			await peer.AnswerAsync(request, new KademliaPingResponse { SenderID = peer.ID, RandomID = request.Message.RandomID });

			// The ping names the peer although the scan has only reached the gate
			Assert.That(await ping.WaitAsync(TimeSpan.FromSeconds(2)), Is.EqualTo(peer.Contact));
			await pairs.Entered.WaitAsync(Timeout);
		} finally {
			pairs.Release();
		}
	}

	/// <summary>Republication looks up several pairs at once, so a silent contact costs one request timeout for them together and not one for each.</summary>
	[Test]
	public async Task RepublicationLooksUpSeveralPairsAtOnce() {
		// A node that runs maintenance often knows only a raw peer that answers nothing, and holds four replicas that are due
		var settings = TestSettings with { RequestTimeout = TimeSpan.FromSeconds(3), MaintenanceInterval = TimeSpan.FromMilliseconds(100) };
		await using var node = StartNode(settings);
		using var silent = new KademliaRawPeer(node.Protocol);
		Assert.That(node.RoutingTable.Add(silent.Contact, true, out _), Is.EqualTo(KademliaContactAdmission.Added));
		var keys = new[] { KademliaID.Random(), KademliaID.Random(), KademliaID.Random(), KademliaID.Random() };
		var now = DateTime.UtcNow;
		foreach (var key in keys)
			node.ReplicaStorage.Set(new KademliaStoredValue(key, [1], now - settings.RepublishInterval, now + TimeSpan.FromHours(1)));

		// Well within the request timeout the peer is asked for more than one of the keys
		var targets = await ReceiveLookupTargetsAsync(silent, TimeSpan.FromSeconds(1.5));
		Assert.That(targets.Intersect(keys).Count(), Is.GreaterThan(1));
	}

	/// <summary>A bucket refresh that falls due starts while a republication still waits for a silent contact.</summary>
	[Test]
	public async Task SlowRepublicationDoesNotHoldUpBucketRefresh() {
		// A node that runs maintenance often on a clock that the test moves knows only a raw peer that answers nothing, and holds a replica that is due
		var clock = new ManualTimeProvider();
		var settings = TestSettings with { RequestTimeout = TimeSpan.FromSeconds(3), MaintenanceInterval = TimeSpan.FromMilliseconds(100) };
		await using var node = StartNode(settings, clock);
		using var silent = new KademliaRawPeer(node.Protocol);
		Assert.That(node.RoutingTable.Add(silent.Contact, true, out _), Is.EqualTo(KademliaContactAdmission.Added));
		var key = KademliaID.Random();
		var now = clock.GetUtcNow().UtcDateTime;
		node.ReplicaStorage.Set(new KademliaStoredValue(key, [1], now - settings.RepublishInterval, now + TimeSpan.FromDays(1)));

		// Maintenance starts the republication, whose lookup the peer leaves unanswered
		var first = await silent.ReceiveAsync(Timeout);
		Assert.That((first?.Message as KademliaFindNodeRequest)?.Target, Is.EqualTo(key));

		// The bucket's refresh falls due meanwhile, and its lookup of a random identifier reaches the peer before the republication's request times out
		clock.Advance(settings.BucketRefreshInterval);
		var targets = await ReceiveLookupTargetsAsync(silent, TimeSpan.FromSeconds(1.5));
		Assert.That(targets.Except([key]), Is.Not.Empty);
	}

	/// <summary>A request of another network gets no answer and no ping back, while the same peer on the node's network is answered.</summary>
	[Test]
	public async Task RequestOfAnotherNetworkGetsNoAnswer() {
		// A node of network 7 receives a ping of network 0 from a raw peer
		await using var node = StartNode(TestSettings with { NetworkID = 7 });
		using var peer = new KademliaRawPeer(node.Protocol);
		await peer.SendAsync(node.LocalEndpoint, ProtocolDispatchType.Request, 99, Ping(peer));
		Assert.That(await peer.ReceiveAsync(TimeSpan.FromMilliseconds(500)), Is.Null);
		Assert.That(node.RoutingTable.Count, Is.Zero);

		// The peer's ping of network 7 is answered under that network
		var (pong, _, _) = await peer.RequestAsync<KademliaPingResponse>(node.LocalEndpoint, Ping(peer) with { NetworkID = 7 }, Timeout);
		Assert.That(pong.NetworkID, Is.EqualTo(7));
		Assert.That(pong.SenderID, Is.EqualTo(node.ID));
	}

	/// <summary>An answer of another network counts as a failed request of the contact that sent it.</summary>
	[Test]
	public async Task AnswerOfAnotherNetworkCountsAsAFailure() {
		// A node of network 7 asks a contact, whose requests name the node's network
		await using var node = StartNode(TestSettings with { NetworkID = 7 });
		using var peer = new KademliaRawPeer(node.Protocol);
		Assert.That(node.RoutingTable.Add(peer.Contact, true, out _), Is.EqualTo(KademliaContactAdmission.Added));
		var lookup = node.FindNodeAsync(KademliaID.Random());
		var request = await peer.ReceiveAsync(Timeout);
		Assert.That(request?.Message, Is.InstanceOf<KademliaFindNodeRequest>());
		Assert.That(request.Message.NetworkID, Is.EqualTo(7));

		// The contact answers for network 8, so the lookup finds no node that answered and the node no longer names the contact
		await peer.AnswerAsync(request, new KademliaFindNodeResponse { NetworkID = 8, SenderID = peer.ID, RandomID = request.Message.RandomID });
		Assert.That(await lookup.WaitAsync(Timeout), Is.Empty);
		Assert.That(node.RoutingTable.GetClosestAnsweringContacts(peer.ID, 5), Is.Empty);
	}

	/// <summary>Nodes of different networks do not join each other.</summary>
	[Test]
	public async Task NodesOfDifferentNetworksStayApart() {
		// A node of network 2 tries to join through a node of network 1, which leaves its ping unanswered
		await using var first = StartNode(TestSettings with { NetworkID = 1 });
		await using var second = StartNode(TestSettings with { NetworkID = 2 });
		Assert.That(async () => await second.BootstrapAsync(first.LocalEndpoint), Throws.InstanceOf<OperationCanceledException>());
		Assert.That(first.RoutingTable.Count, Is.Zero);
		Assert.That(second.RoutingTable.Count, Is.Zero);

		// A third node of network 1 joins as usual
		await using var third = StartNode(TestSettings with { NetworkID = 1 });
		Assert.That(await third.BootstrapAsync(first.LocalEndpoint), Is.EqualTo(first.Contact));
	}

	/// <summary>A node keeps its own copy of a value it publishes and returns a copy of a value it finds, so neither caller nor node changes the other's.</summary>
	[Test]
	public async Task NodeCopiesTheValuesItIsGivenAndReturns() {
		// A node alone publishes a value, which the caller then changes
		await using var node = StartNode(TestSettings);
		var key = KademliaID.Random();
		var value = new byte[] { 1, 2, 3 };
		await node.StoreAsync(key, value);
		value[0] = 9;

		// The node still finds the published value, and changing what it returned changes nothing it holds
		var found = await node.FindValueAsync(key);
		Assert.That(found, Is.EqualTo(new byte[] { 1, 2, 3 }));
		found[1] = 9;
		Assert.That(await node.FindValueAsync(key), Is.EqualTo(new byte[] { 1, 2, 3 }));
	}

	// A started node on the loopback address, or on another address, with its own storages
	private static KademliaNode StartNode(KademliaSettings settings, TimeProvider clock = null, IPAddress address = null) {
		// The node listens on a port the system chooses
		var node = new KademliaNodeBuilder(new IPEndPoint(address ?? IPAddress.Loopback, 0))
			.WithSettings(settings)
			.WithTimeProvider(clock ?? TimeProvider.System)
			.Build();
		node.Start();
		return node;
	}

	// The targets of the FIND_NODE requests that reach a raw peer within a time, none of which the peer answers
	private static async Task<HashSet<KademliaID>> ReceiveLookupTargetsAsync(KademliaRawPeer peer, TimeSpan duration) {
		// Every datagram within the time is read, and other messages than FIND_NODE are passed over
		var targets = new HashSet<KademliaID>();
		var elapsed = Stopwatch.StartNew();
		while (elapsed.Elapsed < duration)
			if ((await peer.ReceiveAsync(duration - elapsed.Elapsed + TimeSpan.FromMilliseconds(1)))?.Message is KademliaFindNodeRequest request)
				targets.Add(request.Target);
		return targets;
	}

	// Stores a value of zeros from a raw peer as a node would, and tells whether the node stored it
	private static Task<bool> StoreFromAsync(KademliaRawPeer peer, KademliaNode node, KademliaID key, int length)
		=> peer.StoreAsync(node.LocalEndpoint, key, new byte[length], false, Timeout);

	// A PING from a raw peer
	private static KademliaPingRequest Ping(KademliaRawPeer peer) => new() { SenderID = peer.ID, RandomID = KademliaID.Random() };

	// A STORE from a raw peer with a token, for an hour
	private static KademliaStoreRequest Store(KademliaRawPeer peer, KademliaID key, byte[] value, byte[] token)
		=> new() { SenderID = peer.ID, RandomID = KademliaID.Random(), Key = key, Value = value, Lifetime = TimeSpan.FromHours(1), Token = token };

	// A FIND_VALUE from a raw peer with a token
	private static KademliaFindValueRequest FindValue(KademliaRawPeer peer, KademliaID key, byte[] token)
		=> new() { SenderID = peer.ID, RandomID = KademliaID.Random(), Key = key, Token = token };

	// A FIND_NODE from a raw peer with a token
	private static KademliaFindNodeRequest FindNode(KademliaRawPeer peer, KademliaID target, byte[] token)
		=> new() { SenderID = peer.ID, RandomID = KademliaID.Random(), Target = target, Token = token };
}
