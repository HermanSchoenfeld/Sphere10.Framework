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
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// Nodes on loopback that a test starts, stops and disposes together, with a view of the whole network that a test checks lookups and storage
/// against.
/// </summary>
internal sealed class KademliaTestNetwork : IAsyncDisposable {
	private readonly List<KademliaNode> _nodes = [];
	private readonly HashSet<KademliaNode> _stopped = [];

	/// <summary>The nodes, in the order they joined, including those stopped.</summary>
	public KademliaNode[] Nodes => _nodes.ToArray();

	/// <summary>The nodes not stopped by <see cref="Stop"/>, in the order they joined.</summary>
	public KademliaNode[] Running => _nodes.Where(x => !_stopped.Contains(x)).ToArray();

	/// <summary>The node that joined at <paramref name="index"/>.</summary>
	public KademliaNode this[int index] => _nodes[index];

	/// <summary>
	/// Starts <paramref name="count"/> nodes, each joining through the first. Identifiers come from <paramref name="random"/> when one is given, so a
	/// seeded generator gives the same network every run, and are cryptographically random otherwise.
	/// </summary>
	public static async Task<KademliaTestNetwork> Create(int count, KademliaSettings settings, TimeProvider clock = null, Random random = null) {
		// An empty network grows by the nodes asked for
		var network = new KademliaTestNetwork();
		await network.Add(count, settings, clock, random);
		return network;
	}

	/// <summary>A random identifier from <paramref name="random"/>, or a cryptographically random one when it is null.</summary>
	public static KademliaID NewID(Random random) {
		// A seeded generator fills the identifier's bytes
		if (random is null)
			return KademliaID.Random();
		var bytes = new byte[KademliaID.ByteLength];
		random.NextBytes(bytes);
		return new KademliaID(bytes);
	}

	/// <summary>Starts <paramref name="count"/> more nodes, each with its own storages, joining one after another through the first running node.</summary>
	public async Task Add(int count, KademliaSettings settings, TimeProvider clock = null, Random random = null) {
		// Each node gets its identifier before it joins, so the identifiers do not depend on timing
		for (var index = 0; index < count; index++)
			await Join(new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0), NewID(random), settings, new KademliaMemoryStorage(), new KademliaMemoryStorage(),
				new KademliaMemoryStorage(), new NoOpLogger(), Scheduler.Asynchronous, clock ?? TimeProvider.System));
	}

	/// <summary>Starts <paramref name="node"/> and, unless it is the first running node, joins it through the first running node.</summary>
	public async Task<KademliaNode> Join(KademliaNode node) {
		// The first node has no one to join through
		var running = Running;
		node.Start();
		_nodes.Add(node);
		using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
		if (running.Length > 0)
			await node.Bootstrap(running[0].LocalEndpoint, timeout.Token);
		return node;
	}

	/// <summary>Stops <paramref name="node"/> without notice to its peers, which then see it as unresponsive.</summary>
	public async Task Stop(KademliaNode node) {
		// A stopped node no longer counts among the running nodes
		_stopped.Add(node);
		await node.DisposeAsync();
	}

	/// <summary>
	/// The <paramref name="count"/> running nodes closest to <paramref name="target"/>, other than <paramref name="excluding"/>, by a sort of the whole
	/// network.
	/// </summary>
	public KademliaContact[] Closest(KademliaID target, int count, KademliaNode excluding = null)
		=> Running.Where(x => x != excluding).OrderBy(x => x.ID ^ target).Take(count).Select(x => x.Contact).ToArray();

	/// <summary>Disposes every node.</summary>
	public async ValueTask DisposeAsync() {
		// A node stopped or disposed already is disposed again harmlessly
		foreach (var node in _nodes)
			await node.DisposeAsync();
	}
}

/// <summary>A clock that moves only when the test moves it.</summary>
internal sealed class ManualTimeProvider : TimeProvider {
	private readonly Synchronized<DateTimeOffset> _now = new(new DateTimeOffset(2026, 12, 21, 0, 0, 0, TimeSpan.Zero));

	/// <summary>The time the test has moved the clock to.</summary>
	public override DateTimeOffset GetUtcNow() => _now.Value;

	/// <summary>Moves the clock forward by <paramref name="duration"/>.</summary>
	public void Advance(TimeSpan duration) {
		// The read and the write form one step
		using (_now.EnterWriteScope())
			_now.Value += duration;
	}
}
