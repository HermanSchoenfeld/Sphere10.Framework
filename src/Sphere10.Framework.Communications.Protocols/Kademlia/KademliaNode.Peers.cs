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

// The node's peers, with the channel and orchestrator of each, the requests the node sends on them, the sweep that closes idle channels and what
// a sighting of a contact sets off.
public sealed partial class KademliaNode {
	private readonly UDPServer _server;
	private readonly SynchronizedDictionary<UDPServer.UDPServerChannel, Peer> _peers;
	private readonly SynchronizedSet<KademliaID> _livenessChecks;
	private readonly SynchronizedSet<IPEndPoint> _verifications;

	/// <summary>
	/// Closes the channels whose deadline has passed and that nothing uses, which a later datagram from their peer opens again. A channel is in use
	/// while it carries a request of this node, and from the arrival of a peer's request until this node's answer to it has left.
	/// </summary>
	public async Task CloseIdleChannelsAsync() {
		// Each channel is checked again as the sweep retires it, so a request that began since the snapshot, in either direction, keeps it open. A
		// channel that was retired and then left open, as by a sweep that failed before it closed the channel, is closed as well.
		CheckOpen();
		var now = Now;
		KeyValuePair<UDPServer.UDPServerChannel, Peer>[] idlePeers;
		using (_peers.EnterReadScope())
			idlePeers = _peers.Where(x => x.Value.CloseAfter <= now).ToArray();
		foreach (var (channel, peer) in idlePeers)
			if (peer.TryRetire(now) || channel.Retired)
				await _server.CloseChannelAsync(channel);
	}

	// Gives a new channel its orchestrator, which starts as the channel is created and finishes when the channel closes. A new channel stays open for
	// the request timeout, in which it must carry a request this node answers or an answer it awaits.
	private void AdoptChannel(UDPServer.UDPServerChannel channel) {
		// A failed message is only logged, and keeps the channel open no longer
		var orchestrator = new ProtocolOrchestrator(channel, Protocol) { Logger = _logger };
		orchestrator.MessageError += (_, _, error) => _logger.Debug($"A message from {channel.Endpoint} failed: {error.Message}");
		var started = orchestrator.StartAsync(CancellationToken.None);
		_peers[channel] = new Peer(orchestrator, started, Now + Settings.RequestTimeout);

		// An open channel starts its orchestrator at once. One that takes longer is watched, and closed if its orchestrator does not start, so that
		// the next message of its peer opens another.
		if (!started.IsCompletedSuccessfully)
			RunInBackground($"Starting the orchestrator of {channel.Endpoint}", async () => {
				// The failure is logged as this work's own
				try {
					await started;
				} catch (Exception) {
					await _server.CloseChannelAsync(channel);
					throw;
				}
			});
	}

	// Sends a request under this node's network and identifier, with a new random identifier and the token its peer last gave, and waits within the
	// request timeout for the response that echoes the random identifier. The response must come from this node's network and from the expected
	// node, if one is expected, and records its sender as having answered. A peer that withholds its answer is asked once more with the token it
	// sent, within a request timeout of its own. A failure the caller did not cause counts against the expected node at that endpoint, unless this
	// node could not give the request a channel. The caller's request is not changed, as each attempt sends a copy of it.
	private async Task<TResponse> SendRequestAsync<TResponse>(IPEndPoint endpoint, KademliaID? expectedID, KademliaMessage request, CancellationToken cancellationToken)
		where TResponse : KademliaMessage {
		// Each peer has its own channel and orchestrator. A channel this node cannot open, such as one beyond its peer limits, is no failure of the peer.
		// The request uses its channel until it ends, which keeps the sweep from it, and a channel the sweep has retired is closed and replaced.
		CheckOpen();
		UDPServer.UDPServerChannel channel;
		Peer peer;
		IDisposable use;
		while (true) {
			channel = await _server.GetChannelAsync(endpoint);
			if (_peers.TryGetValue(channel, out peer) && channel.TryEnterUseScope(out use))
				break;
			await _server.CloseChannelAsync(channel);
		}
		peer.KeepUntil(Now + Settings.RequestTimeout);

		// The request's own timeout joins the caller's token and the node's shutdown
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdownToken);
		timeout.CancelAfter(Settings.RequestTimeout);
		try {
			// A response that does not echo the request's random ID leaves the request waiting, so a forged one cannot end it. A response from the expected
			// node proves the peer's endpoint, keeps its channel open and gives its token, which a withheld answer asks for.
			await peer.Started;
			TResponse response;
			var attempts = 0;
			do {
				if (attempts > 0)
					timeout.CancelAfter(Settings.RequestTimeout);
				var attempt = request with { NetworkID = Settings.NetworkID, SenderID = ID, RandomID = KademliaID.Random(), Token = peer.Token };
				response = await peer.Orchestrator.SendRequestAsync<TResponse>(attempt, x => x.RandomID == attempt.RandomID, timeout.Token);
				if (response.NetworkID != Settings.NetworkID)
					throw new ProtocolException($"{endpoint} answered for network {response.NetworkID}, and this node belongs to network {Settings.NetworkID}");
				if (response.SenderID == ID || (expectedID is { } id && response.SenderID != id))
					throw new ProtocolException($"{endpoint} answered as {response.SenderID}");
				peer.Answered(response.Token, Now + Settings.ChannelIdleTimeout);
			} while (response.Withheld && ++attempts < 2);
			if (response.Withheld)
				throw new ProtocolException($"{endpoint} withheld its answer twice");
			ContactSeen(new KademliaContact(response.SenderID, endpoint), true);
			return response;
		} catch (Exception) when (!cancellationToken.IsCancellationRequested) {
			// A request that the node's disposal cut off says so. Otherwise an unanswered, misdirected or failed request counts towards the eviction of
			// the expected node at this endpoint, unless the channel's orchestrator never started, which is this node's failure.
			CheckOpen();
			if (expectedID.HasValue && peer.Started.IsCompletedSuccessfully)
				RoutingTable.RecordFailure(new KademliaContact(expectedID.Value, endpoint));
			throw;
		} finally {
			use.Dispose();
		}
	}

	// Records a contact as seen, as having answered a request of this node or only as having sent one. A new contact that answered receives the pairs
	// whose k closest nodes it joins, if this node is the closest to them, a contact that only sent a request is pinged so that its answer admits it,
	// and a full bucket's least recently seen contact must answer a ping to keep its place. All of it runs in the background, so the message that
	// brought the sighting is not held up.
	private void ContactSeen(KademliaContact contact, bool answered) {
		// The routing table decides what the contact's arrival changes
		var admission = RoutingTable.Add(contact, answered, out var leastRecentlySeen);
		if (admission == KademliaContactAdmission.Added) {
			RunInBackground($"Handing pairs over to {contact}", async () => {
				// A node without pairs has nothing to hand over. Otherwise one snapshot of the other contacts serves every pair, which is measured
				// against it without sorting.
				var now = Now;
				var pairs = OriginatorStorage.GetAll().Concat(ReplicaStorage.GetAll()).Where(x => x.ExpiresOn > now).ToArray();
				if (pairs.Length == 0)
					return;
				var others = RoutingTable.Contacts.Where(x => x.ID != contact.ID).Select(x => x.ID).ToArray();
				foreach (var pair in pairs) {
					// A pair is handed over when no other contact is closer to it than this node, and fewer than k others are closer to it than the new
					// contact, which is then among its k closest nodes. Most pairs leave the scan at the first contact that is closer than this node.
					var ownDistance = ID ^ pair.Key;
					var contactDistance = contact.ID ^ pair.Key;
					var closerThanContact = 0;
					var isDue = true;
					foreach (var other in others) {
						var distance = other ^ pair.Key;
						if (distance < ownDistance || (distance < contactDistance && ++closerThanContact >= Settings.BucketCapacity)) {
							isDue = false;
							break;
						}
					}

					// The pair keeps what remains of its lifetime
					if (isDue)
						await StoreAtAsync([contact], pair.Key, pair.Value, pair.ExpiresOn - now, false, _shutdownToken);
				}
			});
		} else if (admission == KademliaContactAdmission.Unverified) {
			// At most k such pings run at once, one for each endpoint, and a ping that fails counts against no contact in the table
			using (_verifications.EnterWriteScope())
				if (_verifications.Count >= Settings.BucketCapacity || !_verifications.Add(contact.Endpoint))
					return;
			RunInBackground($"The ping that would admit {contact}", async () => {
				try {
					// An answer from the claimed identifier admits the contact
					await SendRequestAsync<KademliaPingResponse>(contact.Endpoint, contact.ID, new KademliaPingRequest(), _shutdownToken);
				} catch (Exception error) {
					_logger.Debug($"{contact} did not answer a ping that would admit it: {error.Message}");
				} finally {
					_verifications.Remove(contact.Endpoint);
				}
			});
		} else if (admission == KademliaContactAdmission.Pending && _livenessChecks.Add(leastRecentlySeen.ID)) {
			// One ping at a time checks the least recently seen contact, whose failure counts towards its replacement
			RunInBackground($"The ping that checks {leastRecentlySeen}", async () => {
				try {
					// An answer moves the contact to the bucket's tail
					await SendRequestAsync<KademliaPingResponse>(leastRecentlySeen.Endpoint, leastRecentlySeen.ID, new KademliaPingRequest(), _shutdownToken);
				} catch (Exception error) {
					_logger.Debug($"{leastRecentlySeen} did not answer a ping: {error.Message}");
				} finally {
					_livenessChecks.Remove(leastRecentlySeen.ID);
				}
			});
		}
	}

	#region Inner Types

	/// <summary>
	/// A peer's orchestrator, the token the peer last gave this node, whether the peer's endpoint is proven and the deadline after which the sweep
	/// may close its channel. The peer's lock guards the deadline, and the channel itself counts what uses it.
	/// </summary>
	private sealed class Peer : CriticalObject {
		private DateTime _closeAfter;
		private bool _proven;
		private byte[] _token;

		/// <summary>Creates the peer of a new channel, which the sweep may close after <paramref name="closeAfter"/>.</summary>
		public Peer(ProtocolOrchestrator orchestrator, Task started, DateTime closeAfter) {
			// A new peer has proven nothing and given no token
			Orchestrator = orchestrator;
			Started = started;
			_closeAfter = closeAfter;
			_token = [];
		}

		/// <summary>The orchestrator of the peer's channel.</summary>
		public ProtocolOrchestrator Orchestrator { get; }

		/// <summary>The start of <see cref="Orchestrator"/>, which a request of this node awaits before it is sent.</summary>
		public Task Started { get; }

		/// <summary>The token the peer last gave this node, which this node's requests to it carry.</summary>
		public byte[] Token {
			get {
				// The token is replaced whole
				using (EnterAccessScope())
					return _token;
			}
		}

		/// <summary>When the sweep may close the channel.</summary>
		public DateTime CloseAfter {
			get {
				// The deadline moves under the lock
				using (EnterAccessScope())
					return _closeAfter;
			}
		}

		/// <summary>
		/// Admits a request from the peer, which proves its endpoint for the rest of the channel's life when its token is valid, and keeps the channel open
		/// for the idle timeout once the endpoint is proven, otherwise for the request timeout.
		/// </summary>
		/// <returns>Whether the peer's endpoint is proven.</returns>
		public bool Admit(bool tokenValid, DateTime now, TimeSpan requestTimeout, TimeSpan idleTimeout) {
			// The deadline only moves later
			using (EnterAccessScope()) {
				_proven |= tokenValid;
				var keepUntil = now + (_proven ? idleTimeout : requestTimeout);
				if (keepUntil > _closeAfter)
					_closeAfter = keepUntil;
				return _proven;
			}
		}

		/// <summary>
		/// Records an answer from the peer, which proves its endpoint, gives its latest token and keeps the channel open until <paramref name="keepUntil"/>.
		/// </summary>
		public void Answered(byte[] token, DateTime keepUntil) {
			// An answer without a token keeps the last one
			using (EnterAccessScope()) {
				_proven = true;
				if (token?.Length > 0)
					_token = token;
				if (keepUntil > _closeAfter)
					_closeAfter = keepUntil;
			}
		}

		/// <summary>Keeps the channel open at least until <paramref name="keepUntil"/>, which a request of this node asks for as it begins.</summary>
		public void KeepUntil(DateTime keepUntil) {
			// The deadline only moves later
			using (EnterAccessScope())
				if (keepUntil > _closeAfter)
					_closeAfter = keepUntil;
		}

		/// <summary>Retires the channel for the sweep when its deadline has passed and nothing uses it.</summary>
		/// <returns>Whether the sweep is to close the channel.</returns>
		public bool TryRetire(DateTime now) {
			// The deadline is read and the channel retired under the lock that moves the deadline, so an exchange that has just kept the channel open
			// is seen. A retirement is final, so a later request takes a new channel.
			using (EnterAccessScope())
				return _closeAfter <= now && Orchestrator.Channel.TryRetire();
		}
	}

	#endregion
}
