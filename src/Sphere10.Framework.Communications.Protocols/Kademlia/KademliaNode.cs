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

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// A node of a Kademlia distributed hash table, which stores and finds key-value pairs among its peers over UDP.
/// </summary>
/// <remarks>
/// <para>The node serves its peers from one <see cref="UDPServer"/> and gives every peer's channel its own <see cref="ProtocolOrchestrator"/>, which
/// answers PING, STORE, FIND_NODE and FIND_VALUE and matches each response to the request awaiting it. The protocol's serializer factory holds the
/// Kademlia messages and nothing else, so a peer cannot make the node build any other type. Every message a peer sends, request or response, records
/// the peer as seen in the <see cref="RoutingTable"/>. FIND_NODE and FIND_VALUE answers leave out the contacts whose last request failed, so a node
/// does not send its peers to nodes that stopped answering.</para>
/// <para>Lookups follow the paper. Each round asks the α closest contacts not yet asked, or all of the k closest not yet asked after a round that
/// found no closer contact, and the lookup ends once the k closest contacts that did not fail have all answered. A value lookup stops at the first
/// value and leaves a cached copy at the closest node that answered without it, whose lifetime halves for every node the lookup found closer to the
/// key.</para>
/// <para>The node keeps the pairs it published, the pairs other nodes stored at it and the cached copies in separate storages. It serves and
/// republishes its own pairs until they are removed from <see cref="OriginatorStorage"/>, while the other copies expire. A STORE of the value a node
/// already holds keeps the later expiry, so a republication with what remains of an old lifetime never cuts a renewed one short. Pairs carry no
/// version, so of two different values the last one stored wins. A new contact receives the pairs whose k closest nodes it joins from the node
/// closest to them.</para>
/// <para>A job of the supplied <see cref="Scheduler"/> removes expired copies, closes idle channels, refreshes buckets that had no lookup and
/// republishes the pairs that are due. A new channel must carry a valid message within the request timeout, and the node keeps channels for at most
/// <see cref="KademliaSettings.MaxPeers"/> peers.</para>
/// </remarks>
public sealed class KademliaNode : AsyncDisposable {
	// The Kademlia messages take consecutive type codes from this one in the protocol's serializer factory
	private const long MessageTypeCodeStart = SerializerFactory.UserTypeCodeStart + 0x4B00;

	private readonly ILogger _logger;
	private readonly Scheduler _scheduler;
	private readonly TimeProvider _timeProvider;
	private readonly UDPServer _server;
	private readonly SynchronizedDictionary<UDPServer.UDPServerChannel, Peer> _peers;
	private readonly SynchronizedSet<KademliaID> _livenessChecks;
	private readonly AsyncSynchronizedGate _maintenance;
	private readonly CancellationTokenSource _shutdown;
	private readonly BaseJob _maintenanceJob;

	/// <summary>Creates a node with a random identifier and storages in memory, which listens on <paramref name="localEndpoint"/> once started.</summary>
	/// <param name="localEndpoint">The endpoint to listen on, whose port 0 lets the system choose a port when the node starts.</param>
	/// <param name="settings">The node's parameters, or null for <see cref="KademliaSettings.Default"/>.</param>
	/// <param name="logger">Receives the node's diagnostics, or null for none.</param>
	public KademliaNode(IPEndPoint localEndpoint, KademliaSettings settings = null, ILogger logger = null)
		: this(localEndpoint, KademliaID.Random(), settings ?? KademliaSettings.Default, new KademliaMemoryStorage(), new KademliaMemoryStorage(),
			new KademliaMemoryStorage(), logger ?? new NoOpLogger(), Scheduler.Asynchronous, TimeProvider.System) {
	}

	/// <summary>Creates a node from all of its parts.</summary>
	/// <param name="localEndpoint">The endpoint to listen on, whose port 0 lets the system choose a port when the node starts.</param>
	/// <param name="id">The node's identifier, which should be random so that nodes spread evenly over the identifier space.</param>
	/// <param name="settings">The node's parameters.</param>
	/// <param name="originatorStorage">Holds the pairs this node published, which it republishes with a renewed lifetime.</param>
	/// <param name="replicaStorage">Holds the pairs other nodes stored at this node, which it republishes with what remains of their lifetime.</param>
	/// <param name="cacheStorage">Holds the copies that lookups left at this node, which it serves until they expire.</param>
	/// <param name="logger">Receives the node's diagnostics.</param>
	/// <param name="scheduler">Runs the maintenance job.</param>
	/// <param name="timeProvider">Tells the time for lifetimes, refreshes and republishes.</param>
	public KademliaNode(IPEndPoint localEndpoint, KademliaID id, KademliaSettings settings, IKademliaStorage originatorStorage,
		IKademliaStorage replicaStorage, IKademliaStorage cacheStorage, ILogger logger, Scheduler scheduler, TimeProvider timeProvider) {
		// Every part is required, and the settings must be in range
		Guard.ArgumentNotNull(localEndpoint, nameof(localEndpoint));
		Guard.ArgumentNotNull(settings, nameof(settings));
		Guard.ArgumentNotNull(originatorStorage, nameof(originatorStorage));
		Guard.ArgumentNotNull(replicaStorage, nameof(replicaStorage));
		Guard.ArgumentNotNull(cacheStorage, nameof(cacheStorage));
		Guard.ArgumentNotNull(logger, nameof(logger));
		Guard.ArgumentNotNull(scheduler, nameof(scheduler));
		Guard.ArgumentNotNull(timeProvider, nameof(timeProvider));
		settings.Validate();
		ID = id;
		Settings = settings;
		OriginatorStorage = originatorStorage;
		ReplicaStorage = replicaStorage;
		CacheStorage = cacheStorage;
		RoutingTable = new KademliaRoutingTable(id, settings, timeProvider);
		_logger = logger;
		_scheduler = scheduler;
		_timeProvider = timeProvider;
		_peers = new SynchronizedDictionary<UDPServer.UDPServerChannel, Peer>();
		_livenessChecks = new SynchronizedSet<KademliaID>();
		_maintenance = new AsyncSynchronizedGate();
		_shutdown = new CancellationTokenSource();

		// The protocol's factory holds only the Kademlia messages, so no peer can make the node build another type. Responses need no handler of
		// their own, as the request awaiting a response takes it.
		var messageFactory = new SerializerFactory();
		messageFactory.Register<object, PureObjectSerializer>();
		Protocol = new ProtocolBuilder(messageFactory)
			.AddSerializers(factory => factory
				.Register(new KademliaPingRequestSerializer(), MessageTypeCodeStart)
				.Register(new KademliaPingResponseSerializer(), MessageTypeCodeStart + 1)
				.Register(new KademliaStoreRequestSerializer(), MessageTypeCodeStart + 2)
				.Register(new KademliaStoreResponseSerializer(), MessageTypeCodeStart + 3)
				.Register(new KademliaFindNodeRequestSerializer(), MessageTypeCodeStart + 4)
				.Register(new KademliaFindNodeResponseSerializer(), MessageTypeCodeStart + 5)
				.Register(new KademliaFindValueRequestSerializer(), MessageTypeCodeStart + 6)
				.Register(new KademliaFindValueResponseSerializer(), MessageTypeCodeStart + 7))
			.AddRequest<KademliaPingRequest>(request => request
				.HandleRequestWith((orchestrator, ping) => {
					// A ping is answered by naming this node
					AcceptRequest(orchestrator, ping);
					return new KademliaPingResponse { SenderID = ID, RandomID = ping.RandomID };
				})
				.HandleResponseWith((_, _, _) => { }))
			.AddRequest<KademliaStoreRequest>(request => request
				.HandleRequestWith((orchestrator, store) => {
					// A pair within the value limit is held as a cached copy or a replica, for at most the value lifetime
					AcceptRequest(orchestrator, store);
					var stored = store.Value.Length <= Settings.MaxValueLength && store.Lifetime > TimeSpan.Zero;
					if (stored) {
						// A copy of the same value keeps the later expiry, and a STORE that meets a concurrent one tries again
						var storage = store.IsCached ? CacheStorage : ReplicaStorage;
						var now = Now;
						var expiresOn = now + (store.Lifetime < Settings.ValueLifetime ? store.Lifetime : Settings.ValueLifetime);
						KademliaStoredValue held, replacement;
						do {
							storage.TryGet(store.Key, out held);
							var keepsExpiry = held is not null && held.ExpiresOn > expiresOn && held.Value.AsSpan().SequenceEqual(store.Value);
							replacement = new KademliaStoredValue(store.Key, store.Value, now, keepsExpiry ? held.ExpiresOn : expiresOn);
						} while (!storage.Replace(held, replacement));
					}
					return new KademliaStoreResponse { SenderID = ID, RandomID = store.RandomID, Stored = stored };
				})
				.HandleResponseWith((_, _, _) => { }))
			.AddRequest<KademliaFindNodeRequest>(request => request
				.HandleRequestWith((orchestrator, findNode) => {
					// The k closest contacts whose last request did not fail are returned, without the node that asked
					var sender = AcceptRequest(orchestrator, findNode);
					return new KademliaFindNodeResponse {
						SenderID = ID,
						RandomID = findNode.RandomID,
						Contacts = RoutingTable.GetClosestAnsweringContacts(findNode.Target, Settings.BucketCapacity, sender.ID)
					};
				})
				.HandleResponseWith((_, _, _) => { }))
			.AddRequest<KademliaFindValueRequest>(request => request
				.HandleRequestWith((orchestrator, findValue) => {
					// A held value is returned, otherwise the k closest contacts as for FIND_NODE
					var sender = AcceptRequest(orchestrator, findValue);
					var value = GetHeldValue(findValue.Key);
					return value is not null
						? new KademliaFindValueResponse { SenderID = ID, RandomID = findValue.RandomID, Value = value }
						: new KademliaFindValueResponse {
							SenderID = ID,
							RandomID = findValue.RandomID,
							Contacts = RoutingTable.GetClosestAnsweringContacts(findValue.Key, Settings.BucketCapacity, sender.ID)
						};
				})
				.HandleResponseWith((_, _, _) => { }))
			.Build();

		// Every channel gets a started orchestrator before it carries a datagram, and the orchestrator finishes when the channel closes
		_server = new UDPServer(localEndpoint) { MaxChannels = settings.MaxPeers };
		_server.ChannelCreated += channel => {
			// A new channel must carry a valid message within the request timeout, and every message keeps it from the idle sweep for the idle timeout
			var orchestrator = new ProtocolOrchestrator(channel, Protocol) { Logger = _logger };
			var peer = new Peer(orchestrator, new Synchronized<DateTime>(Now + Settings.RequestTimeout));
			orchestrator.ReceivedMessage += _ => peer.CloseAfter.Value = Now + Settings.ChannelIdleTimeout;
			orchestrator.MessageError += (_, _, error) => _logger.Debug($"A message from {channel.Endpoint} failed: {error.Message}");
			Guard.Ensure(orchestrator.Start(CancellationToken.None).IsCompletedSuccessfully, $"The orchestrator of {channel.Endpoint} did not start");
			_peers[channel] = peer;
		};
		_server.ChannelDestroyed += channel => _peers.Remove(channel);

		// The maintenance job does what is due at every interval, and skips an interval while its previous run still works
		_maintenanceJob = JobBuilder
			.For(() => _ = Task.Run(async () => {
				// A run that is still going makes this one skip
				if (!_maintenance.TryEnterScope(out var admission))
					return;
				using (admission) {
					try {
						// Expired copies go first, then the channels whose idle deadline has passed, which a later datagram reopens
						ExpireValues();
						var now = Now;
						UDPServer.UDPServerChannel[] idleChannels;
						using (_peers.EnterReadScope())
							idleChannels = _peers.Where(x => x.Value.CloseAfter.Value <= now).Select(x => x.Key).ToArray();
						foreach (var channel in idleChannels)
							await _server.CloseChannel(channel);

						// Refreshes and republishes ask the network, so they come last
						await RefreshBuckets(Settings.BucketRefreshInterval, _shutdown.Token);
						await Republish(_shutdown.Token);
					} catch (OperationCanceledException) when (_shutdown.IsCancellationRequested) {
						// Shutdown ends the run
					} catch (Exception error) {
						_logger.Exception(error, $"Maintenance of Kademlia node {ID} failed");
					}
				}
			}))
			.Called($"Kademlia node {id} maintenance")
			.Repeat.OnInterval(settings.MaintenanceInterval)
			.Build();
	}

	/// <summary>The node's identifier.</summary>
	public KademliaID ID { get; }

	/// <summary>The node's parameters.</summary>
	public KademliaSettings Settings { get; }

	/// <summary>The node's contacts.</summary>
	public KademliaRoutingTable RoutingTable { get; }

	/// <summary>The pairs this node published.</summary>
	public IKademliaStorage OriginatorStorage { get; }

	/// <summary>The pairs other nodes stored at this node.</summary>
	public IKademliaStorage ReplicaStorage { get; }

	/// <summary>The copies that lookups left at this node.</summary>
	public IKademliaStorage CacheStorage { get; }

	/// <summary>The node's wire protocol, whose serializer factory holds only the Kademlia messages.</summary>
	public Protocol Protocol { get; }

	/// <summary>The endpoint the node listens on while it runs, otherwise the endpoint it was created with.</summary>
	public IPEndPoint LocalEndpoint => _server.LocalEndpoint;

	/// <summary>The node's identifier and <see cref="LocalEndpoint"/>, which is how other nodes on the same host reach it.</summary>
	public KademliaContact Contact => new(ID, LocalEndpoint);

	/// <summary>Whether the node's socket is bound and serving.</summary>
	public bool Running => _server.Running;

	private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

	/// <summary>Binds the node's socket and schedules its maintenance job, after which <see cref="LocalEndpoint"/> names the bound port.</summary>
	public void Start() {
		// The server binds before it returns its task, so a bind failure is thrown here
		_ = _server.Run().WithExceptionHandler(error => _logger.Exception(error, $"The UDP server of Kademlia node {ID} failed"));

		// The maintenance job then runs at every interval
		_scheduler.AddJob(_maintenanceJob);
	}

	/// <summary>
	/// Joins the network through the node at <paramref name="endpoint"/>. The node pings it to learn its identifier, looks up its own ID and then
	/// refreshes every distance range farther away than its closest neighbour, which fills the routing table and makes the node known across the
	/// network.
	/// </summary>
	/// <returns>The contact of the node at <paramref name="endpoint"/>.</returns>
	public async Task<KademliaContact> Bootstrap(IPEndPoint endpoint, CancellationToken cancellationToken = default) {
		// The known node names itself in its answer to a ping, which records it as seen
		var known = await Ping(endpoint, cancellationToken);

		// A lookup of the node's own ID finds its neighbours and introduces it to them
		await Lookup(ID, false, cancellationToken);

		// Each range of identifiers that share fewer leading bits with this node than its closest neighbour does gets a lookup of a random identifier in
		// it, as the paper does. The routing table has not split a bucket for most of these ranges yet, so refreshing its buckets would leave them out.
		var neighbour = RoutingTable.GetClosestContacts(ID, 1);
		var farRanges = neighbour.Length == 0 ? 0 : ID.SharedPrefixLength(neighbour[0].ID);
		for (var sharedBits = 0; sharedBits < farRanges; sharedBits++)
			await Lookup((ID ^ default(KademliaID).WithBitSet(sharedBits)).RandomWithPrefix(sharedBits + 1), false, cancellationToken);
		return known;
	}

	/// <summary>Asks the node at <paramref name="endpoint"/> whether it is online.</summary>
	/// <returns>The contact of the node that answered.</returns>
	public async Task<KademliaContact> Ping(IPEndPoint endpoint, CancellationToken cancellationToken = default) {
		// The answer names the node at the endpoint
		Guard.ArgumentNotNull(endpoint, nameof(endpoint));
		var request = new KademliaPingRequest { SenderID = ID, RandomID = KademliaID.Random() };
		var response = await SendRequest<KademliaPingResponse>(endpoint, null, request, cancellationToken);
		return new KademliaContact(response.SenderID, endpoint);
	}

	/// <summary>
	/// Publishes a key-value pair. The node holds the pair as its own, stores it at the k closest nodes to the key and republishes it every
	/// <see cref="KademliaSettings.OriginatorRepublishInterval"/> until it is removed from <see cref="OriginatorStorage"/>.
	/// </summary>
	/// <returns>The nodes that stored the pair, which is none when the node knows no other node.</returns>
	public async Task<KademliaContact[]> Store(KademliaID key, byte[] value, CancellationToken cancellationToken = default) {
		// The node holds what it publishes, so it serves the pair and republishes it
		Guard.ArgumentNotNull(value, nameof(value));
		Guard.Argument(value.Length <= Settings.MaxValueLength, nameof(value),
			$"The value is {value.Length} bytes long, more than the {Settings.MaxValueLength} allowed");
		var now = Now;
		OriginatorStorage.Set(new KademliaStoredValue(key, value, now, now + Settings.ValueLifetime));

		// The pair is stored at the k closest nodes to its key
		var lookup = await Lookup(key, false, cancellationToken);
		return await StoreAt(lookup.Closest, key, value, Settings.ValueLifetime, false, cancellationToken);
	}

	/// <summary>
	/// Finds the value of <paramref name="key"/>, in this node's storages or else by a value lookup, which leaves a cached copy at the closest node
	/// that answered without the value.
	/// </summary>
	/// <returns>The value, or null when neither this node nor any node the lookup reached holds it.</returns>
	public async Task<byte[]> FindValue(KademliaID key, CancellationToken cancellationToken = default) {
		// A value this node holds needs no lookup
		var held = GetHeldValue(key);
		if (held is not null)
			return held;

		// Otherwise a value lookup asks ever closer nodes
		var lookup = await Lookup(key, true, cancellationToken);
		if (lookup.Value is null)
			return null;

		// The closest node that answered without the value caches it, for a lifetime that halves for every node found closer to the key
		var cacheLifetime = TimeSpan.FromTicks(Settings.ValueLifetime.Ticks >> Math.Min(lookup.Separation, 62));
		if (lookup.CacheTarget is not null && cacheLifetime >= TimeSpan.FromSeconds(1))
			await StoreAt([lookup.CacheTarget], key, lookup.Value, cacheLifetime, true, cancellationToken);
		return lookup.Value;
	}

	/// <summary>Finds the k nodes closest to <paramref name="target"/> that answer, by a node lookup.</summary>
	public async Task<KademliaContact[]> FindNode(KademliaID target, CancellationToken cancellationToken = default)
		=> (await Lookup(target, false, cancellationToken)).Closest;

	/// <summary>Refreshes every bucket that had no lookup for <paramref name="idleTime"/>, with a lookup of a random identifier in its range.</summary>
	public async Task RefreshBuckets(TimeSpan idleTime, CancellationToken cancellationToken = default) {
		// Each lookup records itself in its bucket, which then waits another interval
		var idleSince = Now - idleTime;
		foreach (var bucket in RoutingTable.Buckets.Where(x => x.LastLookup <= idleSince))
			await Lookup(bucket.Prefix.RandomWithPrefix(bucket.Depth), false, cancellationToken);
	}

	/// <summary>
	/// Republishes the pairs that are due. A pair another node stored here is due <see cref="KademliaSettings.RepublishInterval"/> after it was last
	/// stored or republished, and goes out with what remains of its lifetime. A pair this node published is due
	/// <see cref="KademliaSettings.OriginatorRepublishInterval"/> after its last publication, and goes out with a renewed lifetime.
	/// </summary>
	/// <remarks>Each pair is read again when its turn comes, and a pair that a STORE or the application replaced meanwhile keeps its replacement.</remarks>
	public async Task Republish(CancellationToken cancellationToken = default) {
		// Replicas go to the k closest nodes, and a replica stored again within the republish interval is left to wait, as its storer sent it on
		foreach (var key in ReplicaStorage.GetAll().Select(x => x.Key)) {
			var now = Now;
			if (!ReplicaStorage.TryGet(key, out var replica) || replica.ExpiresOn <= now || now - replica.StoredOn < Settings.RepublishInterval)
				continue;
			var lookup = await Lookup(key, false, cancellationToken);
			await StoreAt(lookup.Closest, key, replica.Value, replica.ExpiresOn - Now, false, cancellationToken);
			ReplicaStorage.Replace(replica, replica with { StoredOn = Now });
		}

		// The node's own pairs live another full lifetime from their republication, unless the application replaced or removed them meanwhile
		foreach (var key in OriginatorStorage.GetAll().Select(x => x.Key)) {
			var now = Now;
			if (!OriginatorStorage.TryGet(key, out var published) || now - published.StoredOn < Settings.OriginatorRepublishInterval
				|| !OriginatorStorage.Replace(published, published with { StoredOn = now, ExpiresOn = now + Settings.ValueLifetime }))
				continue;
			var lookup = await Lookup(key, false, cancellationToken);
			await StoreAt(lookup.Closest, key, published.Value, Settings.ValueLifetime, false, cancellationToken);
		}
	}

	/// <summary>
	/// Removes the replicas and cached copies whose lifetime has ended. The pairs this node published stay until they are removed from
	/// <see cref="OriginatorStorage"/>, as the node renews their lifetime.
	/// </summary>
	public void ExpireValues() {
		// A copy stored again since the snapshot is kept
		var now = Now;
		foreach (var storage in new[] { ReplicaStorage, CacheStorage })
			foreach (var expired in storage.GetAll().Where(x => x.ExpiresOn <= now))
				storage.Remove(expired);
	}

	/// <summary>Stops the maintenance job, cancels the node's requests and stops the server, which closes every peer's channel.</summary>
	protected override async ValueTask DisposeInternalAsync() {
		// Lookups and background requests watch the shutdown token
		_shutdown.Cancel();
		_scheduler.RemoveJob(_maintenanceJob);

		// Closing the channels finishes their orchestrators, which cancels the requests they await
		await _server.DisposeAsync();
	}

	// The paper's node lookup, which finds the k closest nodes to the target that answer, or for a value lookup stops at the first node holding the
	// target's value
	private async Task<LookupResult> Lookup(KademliaID target, bool findValue, CancellationToken cancellationToken) {
		// The lookup postpones the refresh of the target's bucket and starts from the closest contacts the node knows
		RoutingTable.RecordLookup(target);
		var known = RoutingTable.GetClosestContacts(target, Settings.BucketCapacity).ToDictionary(x => x.ID);
		var asked = new HashSet<KademliaID>();
		var failed = new HashSet<KademliaID>();
		var answeredWithoutValue = new List<KademliaContact>();
		var closestDistance = known.Keys.Select(x => x ^ target).DefaultIfEmpty(KademliaID.Max).Min();
		var widen = false;
		while (true) {
			// The k closest contacts that did not fail make the shortlist, and the lookup ends once all of them have answered
			var shortlist = known.Values.Where(x => !failed.Contains(x.ID)).OrderBy(x => x.ID ^ target).Take(Settings.BucketCapacity).ToArray();
			var round = shortlist.Where(x => !asked.Contains(x.ID)).Take(widen ? Settings.BucketCapacity : Settings.LookupParallelism).ToArray();
			if (round.Length == 0)
				return new LookupResult(shortlist, null, null, 0);
			asked.UnionWith(round.Select(x => x.ID));

			// The round's requests run at once, and a contact that fails leaves the lookup
			var answers = await Task.WhenAll(round.Select(async contact => {
				try {
					// A value lookup asks for the value, which a node without it answers with contacts
					LookupAnswer answer;
					if (findValue) {
						var valueResponse = await SendRequest<KademliaFindValueResponse>(contact.Endpoint, contact.ID,
							new KademliaFindValueRequest { SenderID = ID, RandomID = KademliaID.Random(), Key = target }, cancellationToken);
						answer = new LookupAnswer(contact, valueResponse.Contacts, valueResponse.Value);
					} else {
						var nodeResponse = await SendRequest<KademliaFindNodeResponse>(contact.Endpoint, contact.ID,
							new KademliaFindNodeRequest { SenderID = ID, RandomID = KademliaID.Random(), Target = target }, cancellationToken);
						answer = new LookupAnswer(contact, nodeResponse.Contacts, null);
					}

					// An answer that names more than the k contacts asked for breaks the protocol, which counts against its sender
					if (answer.Contacts.Length <= Settings.BucketCapacity)
						return answer;
					RoutingTable.RecordFailure(contact.ID);
					throw new ProtocolException($"{contact} named {answer.Contacts.Length} contacts, more than the {Settings.BucketCapacity} asked for");
				} catch (Exception error) when (!cancellationToken.IsCancellationRequested) {
					_logger.Debug($"{contact} failed a lookup of {target}: {error.Message}");
					return new LookupAnswer(contact, null, null);
				}
			}));
			cancellationToken.ThrowIfCancellationRequested();

			// Answers add the contacts they name, other than this node
			foreach (var answer in answers) {
				if (answer.Contacts is null) {
					failed.Add(answer.Contact.ID);
					continue;
				}
				if (answer.Value is null)
					answeredWithoutValue.Add(answer.Contact);
				foreach (var learned in answer.Contacts.Where(x => x.ID != ID && !known.ContainsKey(x.ID)))
					known.Add(learned.ID, learned);
			}

			// The first value ends a value lookup, naming the closest node that answered without it and the nodes found closer to the key
			var found = answers.FirstOrDefault(x => x.Value is not null);
			if (found is not null) {
				var cacheTarget = answeredWithoutValue.OrderBy(x => x.ID ^ target).FirstOrDefault();
				var separation = cacheTarget is null ? 0 : known.Values.Count(x => !failed.Contains(x.ID) && (x.ID ^ target) < (cacheTarget.ID ^ target));
				return new LookupResult(shortlist, found.Value, cacheTarget, separation);
			}

			// A round that brings no closer contact widens the next round to all of the k closest not yet asked
			var roundDistance = known.Values.Where(x => !failed.Contains(x.ID)).Select(x => x.ID ^ target).DefaultIfEmpty(KademliaID.Max).Min();
			widen = roundDistance >= closestDistance;
			if (roundDistance < closestDistance)
				closestDistance = roundDistance;
		}
	}

	// Sends a STORE of the pair to every contact at once and returns those that stored it, as a contact that fails only counts against itself
	private async Task<KademliaContact[]> StoreAt(IEnumerable<KademliaContact> contacts, KademliaID key, byte[] value, TimeSpan lifetime, bool isCached,
		CancellationToken cancellationToken) {
		// Each contact answers for itself
		var storers = await Task.WhenAll(contacts.Select(async contact => {
			try {
				// A contact may decline the pair
				var request = new KademliaStoreRequest {
					SenderID = ID, RandomID = KademliaID.Random(), Key = key, Value = value, Lifetime = lifetime, IsCached = isCached
				};
				var response = await SendRequest<KademliaStoreResponse>(contact.Endpoint, contact.ID, request, cancellationToken);
				return response.Stored ? contact : null;
			} catch (Exception error) when (!cancellationToken.IsCancellationRequested) {
				_logger.Debug($"{contact} did not store {key}: {error.Message}");
				return null;
			}
		}));
		cancellationToken.ThrowIfCancellationRequested();
		return storers.Where(x => x is not null).ToArray();
	}

	// Sends a request and waits within the request timeout for the response that echoes its random ID, which must come from the expected node, if one
	// is expected, and records its sender as seen. A failure the caller did not cause counts against the expected node, unless this node could not give
	// the request a channel.
	private async Task<TResponse> SendRequest<TResponse>(IPEndPoint endpoint, KademliaID? expectedID, KademliaMessage request, CancellationToken cancellationToken)
		where TResponse : KademliaMessage {
		// Each peer has its own channel and orchestrator, and a channel this node cannot open, such as one beyond its peer limit, is no failure of the peer
		var channel = await _server.GetChannel(endpoint);
		if (!_peers.TryGetValue(channel, out var peer))
			throw new ProtocolException($"The channel of {endpoint} closed");
		peer.CloseAfter.Value = Now + Settings.ChannelIdleTimeout;

		// The request's own timeout joins the caller's token and the node's shutdown
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdown.Token);
		timeout.CancelAfter(Settings.RequestTimeout);
		try {
			// A response that does not echo the request's random ID leaves the request waiting, so a forged one cannot end it
			var response = await peer.Orchestrator.SendRequest<TResponse>(request, x => x.RandomID == request.RandomID, timeout.Token);

			// The response must come from the expected node
			if (response.SenderID == ID || (expectedID is { } id && response.SenderID != id))
				throw new ProtocolException($"{endpoint} answered as {response.SenderID}");
			ContactSeen(new KademliaContact(response.SenderID, endpoint));
			return response;
		} catch (Exception) when (expectedID.HasValue && !cancellationToken.IsCancellationRequested && !_shutdown.IsCancellationRequested) {
			// Unanswered, misdirected and failed requests count towards the expected node's eviction
			RoutingTable.RecordFailure(expectedID.Value);
			throw;
		}
	}

	// Refuses a request that claims this node's ID and records the request's sender as seen
	private KademliaContact AcceptRequest(ProtocolOrchestrator orchestrator, KademliaMessage request) {
		// The sender is reached at the endpoint its datagram came from
		var sender = new KademliaContact(request.SenderID, ((UDPServer.UDPServerChannel)orchestrator.Channel).Endpoint);
		if (sender.ID == ID)
			throw new ProtocolException($"A request from {sender.Endpoint} claimed this node's ID");
		ContactSeen(sender);
		return sender;
	}

	// Records a contact as seen. A new contact receives the pairs whose k closest nodes it joins, if this node is the closest to them, and a full
	// bucket's least recently seen contact must answer a ping to keep its place.
	private void ContactSeen(KademliaContact contact) {
		// The routing table decides what the contact's arrival changes
		var admission = RoutingTable.Add(contact, out var leastRecentlySeen);
		if (admission == KademliaContactAdmission.Added) {
			// A pair is handed over when the new contact is among its k closest nodes and no other node is closer to it than this one
			var now = Now;
			var handOvers = OriginatorStorage.GetAll()
				.Concat(ReplicaStorage.GetAll())
				.Where(x => x.ExpiresOn > now)
				.Where(x => {
					var closest = RoutingTable.GetClosestContacts(x.Key, Settings.BucketCapacity);
					return closest.Any(c => c.ID == contact.ID) && closest.Where(c => c.ID != contact.ID).All(c => (c.ID ^ x.Key) > (ID ^ x.Key));
				})
				.ToArray();
			if (handOvers.Length > 0)
				_ = Task.Run(async () => {
					try {
						// Each pair keeps what remains of its lifetime
						foreach (var pair in handOvers)
							await StoreAt([contact], pair.Key, pair.Value, pair.ExpiresOn - now, false, _shutdown.Token);
					} catch (Exception error) when (!_shutdown.IsCancellationRequested) {
						_logger.Exception(error, $"Handing pairs over to {contact} failed");
					}
				});
		} else if (admission == KademliaContactAdmission.Pending && _livenessChecks.Add(leastRecentlySeen.ID)) {
			// One ping at a time checks the least recently seen contact, whose failure counts towards its replacement
			_ = Task.Run(async () => {
				try {
					// An answer moves the contact to the bucket's tail
					await SendRequest<KademliaPingResponse>(leastRecentlySeen.Endpoint, leastRecentlySeen.ID,
						new KademliaPingRequest { SenderID = ID, RandomID = KademliaID.Random() }, _shutdown.Token);
				} catch (Exception error) {
					_logger.Debug($"{leastRecentlySeen} did not answer a ping: {error.Message}");
				} finally {
					_livenessChecks.Remove(leastRecentlySeen.ID);
				}
			});
		}
	}

	// The value this node holds under the key, from its own pairs or else from its unexpired replicas and cached copies
	private byte[] GetHeldValue(KademliaID key) {
		// The node serves its own pairs for as long as it holds them, and an expired copy no longer
		if (OriginatorStorage.TryGet(key, out var published))
			return published.Value;
		var now = Now;
		foreach (var storage in new[] { ReplicaStorage, CacheStorage })
			if (storage.TryGet(key, out var held) && held.ExpiresOn > now)
				return held.Value;
		return null;
	}

	#region Inner Types

	/// <summary>A peer's orchestrator and the time from which the idle sweep may close its channel.</summary>
	/// <param name="Orchestrator">The orchestrator of the peer's channel.</param>
	/// <param name="CloseAfter">When the idle sweep may close the channel, which every message the channel carries moves to the idle timeout from then.</param>
	private sealed record Peer(ProtocolOrchestrator Orchestrator, Synchronized<DateTime> CloseAfter);

	/// <summary>A lookup's answer from one contact.</summary>
	/// <param name="Contact">The contact that was asked.</param>
	/// <param name="Contacts">The contacts it named, or null when it failed.</param>
	/// <param name="Value">The value it returned to a value lookup, or null.</param>
	private sealed record LookupAnswer(KademliaContact Contact, KademliaContact[] Contacts, byte[] Value);

	/// <summary>The outcome of a lookup.</summary>
	/// <param name="Closest">The closest contacts that answered, the closest first.</param>
	/// <param name="Value">The value a value lookup found, or null.</param>
	/// <param name="CacheTarget">The closest contact that answered a value lookup without the value, or null.</param>
	/// <param name="Separation">The contacts the lookup found closer to the key than the cache target.</param>
	private sealed record LookupResult(KademliaContact[] Closest, byte[] Value, KademliaContact CacheTarget, int Separation);

	#endregion
}
