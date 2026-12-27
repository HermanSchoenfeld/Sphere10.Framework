// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// Tests how a <see cref="KademliaNode"/> ends: its disposal waits for the work the node started, and a disposed node refuses its calls rather than
/// answer that it found nothing.
/// </summary>
[TestFixture]
public class KademliaNodeDisposalTests {
	// How long a test waits for something it expects
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

	// Short timeouts keep failures quick on loopback, nodes on one host share an address, and maintenance stays out of the tests' way unless a test
	// asks for it
	private static readonly KademliaSettings TestSettings = KademliaSettings.Default with {
		RequestTimeout = TimeSpan.FromMilliseconds(500),
		MaintenanceInterval = TimeSpan.FromMinutes(30),
		MaxPeersPerAddress = KademliaSettings.Default.MaxPeers
	};

	/// <summary>Every call on a disposed node says that the node is disposed.</summary>
	[Test]
	public async Task DisposedNodeRefusesItsCalls() {
		// Of two nodes that know each other, the second is disposed
		await using var network = await KademliaTestNetwork.CreateAsync(2, TestSettings);
		var (other, node) = (network[0], network[1]);
		await node.DisposeAsync();

		// Lookups, publications and requests are refused, and the refused publication left no pair behind
		var key = KademliaID.Random();
		Assert.That(async () => await node.FindValueAsync(key), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(async () => await node.FindNodeAsync(key), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(async () => await node.StoreAsync(key, [1]), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(async () => await node.PingAsync(other.LocalEndpoint), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(async () => await node.BootstrapAsync(other.LocalEndpoint), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(node.OriginatorStorage.Count, Is.Zero);

		// So are the node's upkeep and a second start
		Assert.That(async () => await node.RefreshBucketsAsync(TimeSpan.Zero), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(async () => await node.RepublishAsync(), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(async () => await node.CloseIdleChannelsAsync(), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(() => node.ExpireValues(), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(() => node.Start(), Throws.InstanceOf<ObjectDisposedException>());
	}

	/// <summary>A lookup that the node's disposal cuts off says that the node is disposed, rather than return what it had found.</summary>
	[Test]
	public async Task LookupCutOffByDisposalSaysSo() {
		// A node knows only a contact that never answers, so its lookup waits the request timeout for it
		var settings = TestSettings with { RequestTimeout = TimeSpan.FromSeconds(3) };
		var node = new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0), settings);
		node.Start();
		using var silent = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		Assert.That(node.RoutingTable.Add(new KademliaContact(KademliaID.Random(), (IPEndPoint)silent.Client.LocalEndPoint), true, out _),
			Is.EqualTo(KademliaContactAdmission.Added));
		var lookup = node.FindNodeAsync(KademliaID.Random());
		await Task.Delay(200);

		// Disposing the node ends the lookup
		await node.DisposeAsync();
		Assert.That(async () => await lookup.WaitAsync(Timeout), Throws.InstanceOf<ObjectDisposedException>());
	}

	/// <summary>Disposal waits for a maintenance run that is at work, so nothing touches the node's storages once the node is disposed.</summary>
	[Test]
	public async Task DisposalWaitsForMaintenance() {
		// A node that runs maintenance often holds its replicas in a storage that holds the next snapshot up
		var replicas = new KademliaGatedStorage();
		var settings = TestSettings with { MaintenanceInterval = TimeSpan.FromMilliseconds(50) };
		var node = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0)).WithSettings(settings).WithReplicaStorage(replicas).Build();
		node.Start();
		replicas.Hold();
		await replicas.Entered.WaitAsync(Timeout);

		// Disposal does not end while the run is inside the storage
		var disposal = node.DisposeAsync().AsTask();
		try {
			await Task.Delay(300);
			Assert.That(disposal.IsCompleted, Is.False);
		} finally {
			replicas.Release();
		}

		// Once the storage lets the run go on, disposal ends, and nothing reads the storage after it
		await disposal.WaitAsync(Timeout);
		var snapshots = replicas.Snapshots;
		await Task.Delay(300);
		Assert.That(replicas.Snapshots, Is.EqualTo(snapshots));
	}

	/// <summary>Disposal waits for the requests the node sent on its own account, such as the ping that would admit a contact.</summary>
	[Test]
	public async Task DisposalWaitsForBackgroundRequests() {
		// A node whose logger holds up the report of a ping that admitted nobody
		var held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var logger = new ActionLogger(message => {
			// Only that report waits, so the node's other diagnostics pass
			if (!message.Contains("did not answer a ping that would admit it"))
				return;
			held.TrySetResult();
			release.Task.Wait();
		}) { Options = LogOptions.VerboseProfile };
		var settings = TestSettings with { RequestTimeout = TimeSpan.FromSeconds(3) };
		var node = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0)).WithSettings(settings).WithLogger(logger).Build();
		node.Start();

		// A raw peer's ping makes the node ping it back, which the raw peer leaves unanswered
		using var peer = new KademliaRawPeer(node.Protocol);
		await peer.RequestAsync<KademliaPingResponse>(node.LocalEndpoint, new KademliaPingRequest { SenderID = peer.ID, RandomID = KademliaID.Random() }, Timeout);
		var verification = await peer.ReceiveAsync(Timeout);
		Assert.That(verification?.Message, Is.InstanceOf<KademliaPingRequest>());

		// Disposal cuts the ping off and does not end while the work that sent it reports its failure
		var disposal = node.DisposeAsync().AsTask();
		try {
			await held.Task.WaitAsync(Timeout);
			await Task.Delay(300);
			Assert.That(disposal.IsCompleted, Is.False);
		} finally {
			release.SetResult();
		}
		await disposal.WaitAsync(Timeout);
	}
}
