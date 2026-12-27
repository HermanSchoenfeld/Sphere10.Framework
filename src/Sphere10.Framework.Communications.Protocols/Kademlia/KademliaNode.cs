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
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// A node of a Kademlia distributed hash table, which stores and finds key-value pairs among its peers over UDP.
/// </summary>
/// <remarks>
/// <para>The node speaks the <see cref="KademliaProtocol"/>, which it builds with itself as the <see cref="IKademliaRequestHandler"/> that answers
/// PING, STORE, FIND_NODE and FIND_VALUE. It serves its peers from one <see cref="UDPServer"/> and gives every peer's channel its own
/// <see cref="ProtocolOrchestrator"/>, which runs the protocol and matches each response to the request awaiting it. A peer enters the
/// <see cref="RoutingTable"/> once it has answered a request of the node, so a peer that only sent a request is first checked with a ping. FIND_NODE
/// and FIND_VALUE answers leave out the contacts whose last request failed, so a node does not send its peers to nodes that stopped answering.</para>
/// <para>Every message names the network of its sender, which is <see cref="KademliaSettings.NetworkID"/>. The node leaves a request of another
/// network unanswered and counts an answer of another network as a failed request.</para>
/// <para>Every response carries a token for the endpoint the request came from. A request proves its endpoint with a valid token from this node, or by
/// arriving on a channel whose peer has answered a request of this node. The node withholds its answer to a FIND_NODE or FIND_VALUE that proves
/// nothing, and to a STORE without a valid token, and sends the token alone, so a request whose source address was forged gets no larger answer than
/// itself. The node repeats a withheld request once with the token it received.</para>
/// <para>Lookups follow the paper. Each round asks the α closest contacts not yet asked, or all of the k closest not yet asked after a round that
/// found no contact closer than the closest that had not failed, and the lookup ends once the k closest contacts that did not fail have all
/// answered. A value lookup stops at the first value that is within <see cref="KademliaSettings.MaxValueLength"/> and that the node's
/// <see cref="IKademliaValueValidator"/> accepts, and leaves a cached copy at the closest node that answered without the value, whose lifetime
/// halves for every node the lookup found closer to the key. A value that is refused counts as a failed request of the node that returned it.</para>
/// <para>The node keeps the pairs it published, the pairs other nodes stored at it and the cached copies in separate storages. It serves and
/// republishes its own pairs until they are removed from <see cref="OriginatorStorage"/>, while the other copies expire. A STORE of the value a node
/// already holds keeps the later expiry, so a republication with what remains of an old lifetime never cuts a renewed one short. A STORE of a new pair
/// must pass the validator and counts against the settings' limits for each storage and for the IP address it came from. Pairs carry no version, so
/// of two different values the last one stored wins. A new contact receives the pairs whose k closest nodes it joins from the node closest to them.
/// The node copies the values it is given and the values it returns.</para>
/// <para>Once started, the node runs its own maintenance loop. At every <see cref="KademliaSettings.MaintenanceInterval"/> the loop removes expired
/// copies, starts a refresh of the buckets that had no lookup and starts a republication of the pairs that are due, each unless its previous run is
/// still going. At every <see cref="KademliaSettings.RequestTimeout"/> it starts a sweep that closes idle channels. A channel stays open for the
/// request timeout after it opens, after this node sends a request on it and after it carries a request from an endpoint that is not proven, and for
/// <see cref="KademliaSettings.ChannelIdleTimeout"/> after it carries an answer to this node or a request from a proven endpoint. Messages that are
/// neither keep no channel open. A channel in use is never closed, which it is while it carries a request of this node and from the arrival of a
/// peer's request until this node's answer has left. The node keeps channels for at most
/// <see cref="KademliaSettings.MaxPeers"/> peers, and <see cref="KademliaSettings.MaxPeersPerAddress"/> of them at one address.</para>
/// <para>Disposing the node ends the loop and waits for it, for the runs it started and for the requests the node sent on its own account, so none
/// of them touches a storage afterwards. A disposed node throws an <see cref="ObjectDisposedException"/> from every operation, as does an operation
/// that the disposal cut off.</para>
/// <para>A <see cref="KademliaNodeBuilder"/> creates a node with an identifier, storages, a validator, a logger or a clock of the application's
/// own.</para>
/// </remarks>
public sealed partial class KademliaNode : AsyncDisposable, IKademliaRequestHandler {
	private readonly ILogger _logger;
	private readonly TimeProvider _timeProvider;
	private readonly SynchronizedSet<Task> _operations;
	private readonly CancellationTokenSource _shutdown;
	private readonly CancellationToken _shutdownToken;
	private bool _closing;

	/// <summary>Creates a node with a random identifier and storages in memory, which listens on <paramref name="localEndpoint"/> once started.</summary>
	/// <param name="localEndpoint">The endpoint to listen on, whose port 0 lets the system choose a port when the node starts.</param>
	/// <param name="settings">The node's parameters, or null for <see cref="KademliaSettings.Default"/>.</param>
	/// <param name="logger">Receives the node's diagnostics, or null for none.</param>
	public KademliaNode(IPEndPoint localEndpoint, KademliaSettings settings = null, ILogger logger = null)
		: this(localEndpoint, KademliaID.Random(), settings ?? KademliaSettings.Default, new KademliaMemoryStorage(), new KademliaMemoryStorage(),
			new KademliaMemoryStorage(), null, logger ?? new NoOpLogger(), TimeProvider.System) {
	}

	/// <summary>Creates a node from all of its parts, which a <see cref="KademliaNodeBuilder"/> supplies.</summary>
	/// <param name="localEndpoint">The endpoint to listen on, whose port 0 lets the system choose a port when the node starts.</param>
	/// <param name="id">The node's identifier, which should be random so that nodes spread evenly over the identifier space.</param>
	/// <param name="settings">The node's parameters.</param>
	/// <param name="originatorStorage">Holds the pairs this node published, which it republishes with a renewed lifetime.</param>
	/// <param name="replicaStorage">Holds the pairs other nodes stored at this node, which it republishes with what remains of their lifetime.</param>
	/// <param name="cacheStorage">Holds the copies that lookups left at this node, which it serves until they expire.</param>
	/// <param name="valueValidator">Decides which pairs the node stores for others and which found values it accepts, or null to accept all.</param>
	/// <param name="logger">Receives the node's diagnostics.</param>
	/// <param name="timeProvider">
	/// Tells the time for lifetimes, refreshes, republishes, tokens and channel deadlines. The maintenance loop paces itself by real time whatever
	/// this provider says.
	/// </param>
	internal KademliaNode(IPEndPoint localEndpoint, KademliaID id, KademliaSettings settings, IKademliaStorage originatorStorage,
		IKademliaStorage replicaStorage, IKademliaStorage cacheStorage, IKademliaValueValidator valueValidator, ILogger logger, TimeProvider timeProvider) {
		// Every part but the validator is required, and the settings must be in range
		Guard.ArgumentNotNull(localEndpoint, nameof(localEndpoint));
		Guard.ArgumentNotNull(settings, nameof(settings));
		Guard.ArgumentNotNull(originatorStorage, nameof(originatorStorage));
		Guard.ArgumentNotNull(replicaStorage, nameof(replicaStorage));
		Guard.ArgumentNotNull(cacheStorage, nameof(cacheStorage));
		Guard.ArgumentNotNull(logger, nameof(logger));
		Guard.ArgumentNotNull(timeProvider, nameof(timeProvider));
		settings.Validate();
		ID = id;
		Settings = settings;
		OriginatorStorage = originatorStorage;
		ReplicaStorage = replicaStorage;
		CacheStorage = cacheStorage;
		RoutingTable = new KademliaRoutingTable(id, settings, timeProvider);
		_valueValidator = valueValidator;
		_logger = logger;
		_timeProvider = timeProvider;
		_peers = new SynchronizedDictionary<UDPServer.UDPServerChannel, Peer>();
		_livenessChecks = new SynchronizedSet<KademliaID>();
		_verifications = new SynchronizedSet<IPEndPoint>();
		_operations = new SynchronizedSet<Task>();
		_wake = new AsyncAutoResetEvent();
		_tokenKey = Tools.Crypto.GenerateCryptographicallyRandomBytes(TokenKeyLength);
		_shutdown = new CancellationTokenSource();
		_shutdownToken = _shutdown.Token;

		// The node answers the protocol's requests itself, and serves every peer's channel from one socket
		Protocol = KademliaProtocol.Build(this);
		_server = new UDPServer(localEndpoint) { MaxChannels = settings.MaxPeers, MaxChannelsPerAddress = settings.MaxPeersPerAddress };
		_server.ChannelCreated += AdoptChannel;
		_server.ChannelDestroyed += channel => _peers.Remove(channel);
	}

	/// <summary>The node's identifier.</summary>
	public KademliaID ID { get; }

	/// <summary>The node's parameters.</summary>
	public KademliaSettings Settings { get; }

	/// <summary>The node's contacts.</summary>
	public KademliaRoutingTable RoutingTable { get; }

	/// <summary>The <see cref="KademliaProtocol"/> that this node answers, whose serializer factory holds only the Kademlia messages.</summary>
	public Protocol Protocol { get; }

	/// <summary>The endpoint the node listens on while it runs, otherwise the endpoint it was created with.</summary>
	public IPEndPoint LocalEndpoint => _server.LocalEndpoint;

	/// <summary>The node's identifier and <see cref="LocalEndpoint"/>, which is how other nodes on the same host reach it.</summary>
	public KademliaContact Contact => new(ID, LocalEndpoint);

	/// <summary>Whether the node's socket is bound and serving.</summary>
	public bool Running => _server.Running;

	private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

	/// <summary>Binds the node's socket and starts its maintenance loop, after which <see cref="LocalEndpoint"/> names the bound port.</summary>
	public void Start() {
		// The server binds before it returns its task, so a bind failure is thrown here
		CheckOpen();
		var serving = _server.RunAsync();
		RunInBackground($"The UDP server of Kademlia node {ID}", () => serving);

		// The loop then runs until the node is disposed
		RunInBackground($"The maintenance loop of Kademlia node {ID}", RunMaintenanceAsync);
	}

	/// <summary>
	/// Ends the maintenance loop, cancels the node's requests and stops the server, which closes every peer's channel, then waits for the work the
	/// node started on its own account to end.
	/// </summary>
	protected override async ValueTask DisposeInternalAsync() {
		// From here on no background work begins, and the work in flight is told to end
		Task[] operations;
		using (_operations.EnterWriteScope()) {
			_closing = true;
			operations = _operations.ToArray();
		}
		_shutdown.Cancel();
		_wake.Set();

		// Closing the channels finishes their orchestrators, which cancels the requests they await
		await _server.DisposeAsync();

		// The loop, its runs and the node's own requests have nothing left to wait for, and none of them runs once this returns
		await Task.WhenAll(operations);
		_shutdown.Dispose();
	}

	// Runs work that outlives the call that began it, which disposal waits for. Work that would begin once disposal has started is not run, and a
	// failure of the work is logged under its description unless the disposal caused it.
	private void RunInBackground(string description, Func<Task> work) {
		// The task joins the set under the lock that its end takes to leave the set, so work that ends at once still finds itself there
		using (_operations.EnterWriteScope()) {
			if (_closing)
				return;
			Task operation = null;
			operation = Task.Run(async () => {
				try {
					// The work reports its own expected failures
					await work();
				} catch (Exception error) {
					if (!_shutdownToken.IsCancellationRequested)
						_logger.Exception(error, $"{description} failed");
				} finally {
					using (_operations.EnterWriteScope())
						_operations.Remove(operation);
				}
			});
			_operations.Add(operation);
		}
	}

	// Refuses an operation once the node's disposal has begun
	private void CheckOpen() => ObjectDisposedException.ThrowIf(_shutdownToken.IsCancellationRequested, this);
}
