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
/// against, and a log of what the nodes it built reported.
/// </summary>
internal sealed class KademliaTestNetwork : IAsyncDisposable {
	private readonly List<KademliaNode> _nodes = [];
	private readonly HashSet<KademliaNode> _stopped = [];
	private readonly List<KademliaForeignEndpoint> _replacements = [];
	private readonly List<string> _replacedEndpoints = [];
	private readonly SynchronizedList<string> _log = new();
	private readonly ILogger _logger;

	/// <summary>Creates a network without nodes.</summary>
	public KademliaTestNetwork() {
		// Every node the network builds reports to one logger, which keeps its lines whatever the build configuration
		_logger = new ActionLogger(_log.Add) { Options = LogOptions.VerboseProfile };
	}

	/// <summary>The nodes, in the order they joined, including those stopped.</summary>
	public KademliaNode[] Nodes => _nodes.ToArray();

	/// <summary>The nodes not stopped by <see cref="StopAsync"/> or <see cref="ReplaceAsync"/>, in the order they joined.</summary>
	public KademliaNode[] Running => _nodes.Where(x => !_stopped.Contains(x)).ToArray();

	/// <summary>The node that joined at <paramref name="index"/>.</summary>
	public KademliaNode this[int index] => _nodes[index];

	/// <summary>
	/// What the nodes built by <see cref="AddAsync"/> have logged so far, in the order logged. A node logs each request of its own that failed and
	/// each error it met, so a network whose nodes all run and answer logs nothing.
	/// </summary>
	public string[] Log => _log.ToArray();

	/// <summary>
	/// The lines of <see cref="Log"/> that name the endpoint of no node that <see cref="ReplaceAsync"/> stopped. In a network whose other nodes all
	/// run and answer, the requests to the stopped nodes are the only ones that fail, so there are no such lines.
	/// </summary>
	public string[] LogOfRunningNodes => _log.Where(line => !_replacedEndpoints.Any(line.Contains)).ToArray();

	/// <summary>
	/// Starts <paramref name="count"/> nodes, each joining through the first. Identifiers come from <paramref name="random"/> when one is given, so a
	/// seeded generator gives the same network every run, and are cryptographically random otherwise.
	/// </summary>
	public static async Task<KademliaTestNetwork> CreateAsync(int count, KademliaSettings settings, TimeProvider clock = null, Random random = null) {
		// An empty network grows by the nodes asked for
		var network = new KademliaTestNetwork();
		await network.AddAsync(count, settings, clock, random);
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
	public async Task AddAsync(int count, KademliaSettings settings, TimeProvider clock = null, Random random = null) {
		// Each node gets its identifier before it joins, so the identifiers do not depend on timing
		for (var index = 0; index < count; index++)
			await JoinAsync(new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0))
				.WithID(NewID(random))
				.WithSettings(settings)
				.WithLogger(_logger)
				.WithTimeProvider(clock ?? TimeProvider.System)
				.Build());
	}

	/// <summary>Starts <paramref name="node"/> and, unless it is the first running node, joins it through the first running node.</summary>
	public async Task<KademliaNode> JoinAsync(KademliaNode node) {
		// The first node has no one to join through. A join that hangs is cut off after two minutes, which leaves a join on a busy machine its time.
		var running = Running;
		node.Start();
		_nodes.Add(node);
		using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
		if (running.Length > 0)
			await node.BootstrapAsync(running[0].LocalEndpoint, timeout.Token);
		return node;
	}

	/// <summary>Stops <paramref name="node"/> without notice to its peers, which then see it as unresponsive.</summary>
	public async Task StopAsync(KademliaNode node) {
		// A stopped node no longer counts among the running nodes
		_stopped.Add(node);
		await node.DisposeAsync();
	}

	/// <summary>
	/// Stops <paramref name="node"/> without notice to its peers and puts a <see cref="KademliaForeignEndpoint"/> at its endpoint. A request to the
	/// stopped node then fails on the answer it gets, rather than after the request timeout, and its sender counts both failures against the node
	/// alike. The network's request timeout can therefore be long, and a running node that answers slowly is not taken for a stopped one.
	/// </summary>
	/// <remarks>A request that was on its way to the node as it stopped still waits out the request timeout.</remarks>
	public async Task ReplaceAsync(KademliaNode node) {
		// The endpoint is read while the node runs, as a disposed node no longer names its port
		var endpoint = node.LocalEndpoint;
		await StopAsync(node);
		var replacement = new KademliaForeignEndpoint(endpoint);
		replacement.Start();
		_replacements.Add(replacement);

		// A log line names a node by its endpoint and goes on after a space, which keeps one port from matching a longer one
		_replacedEndpoints.Add($"{endpoint} ");
	}

	/// <summary>
	/// The <paramref name="count"/> running nodes closest to <paramref name="target"/>, other than <paramref name="excluding"/>, by a sort of the whole
	/// network.
	/// </summary>
	public KademliaContact[] Closest(KademliaID target, int count, KademliaNode excluding = null)
		=> Running.Where(x => x != excluding).OrderBy(x => x.ID ^ target).Take(count).Select(x => x.Contact).ToArray();

	/// <summary>Disposes every node, and every endpoint that replaced one.</summary>
	public async ValueTask DisposeAsync() {
		// A node stopped or disposed already is disposed again harmlessly
		foreach (var node in _nodes)
			await node.DisposeAsync();
		foreach (var replacement in _replacements)
			await replacement.DisposeAsync();
	}
}
