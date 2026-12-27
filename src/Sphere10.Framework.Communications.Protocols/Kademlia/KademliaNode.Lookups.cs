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

// The operations an application asks of the node, which are joining a network, pinging, publishing and finding, and the paper's lookup that
// they share.
public sealed partial class KademliaNode {
	/// <summary>
	/// Joins the network through the node at <paramref name="endpoint"/>. The node pings it to learn its identifier, looks up its own ID and then
	/// refreshes every distance range farther away than its closest neighbour, which fills the routing table and makes the node known across the
	/// network.
	/// </summary>
	/// <returns>The contact of the node at <paramref name="endpoint"/>.</returns>
	public async Task<KademliaContact> BootstrapAsync(IPEndPoint endpoint, CancellationToken cancellationToken = default) {
		// The known node names itself in its answer to a ping, which records it as seen
		CheckOpen();
		var known = await PingAsync(endpoint, cancellationToken);

		// A lookup of the node's own ID finds its neighbours and introduces it to them
		await LookupAsync(ID, false, cancellationToken);

		// Each range of identifiers that share fewer leading bits with this node than its closest neighbour does gets a lookup of a random identifier in
		// it, as the paper does. The routing table has not split a bucket for most of these ranges yet, so refreshing its buckets would leave them out.
		var neighbour = RoutingTable.GetClosestContacts(ID, 1);
		var farRanges = neighbour.Length == 0 ? 0 : ID.SharedPrefixLength(neighbour[0].ID);
		for (var sharedBits = 0; sharedBits < farRanges; sharedBits++)
			await LookupAsync((ID ^ default(KademliaID).WithBitSet(sharedBits)).RandomWithPrefix(sharedBits + 1), false, cancellationToken);
		return known;
	}

	/// <summary>Asks the node at <paramref name="endpoint"/> whether it is online.</summary>
	/// <returns>The contact of the node that answered.</returns>
	public async Task<KademliaContact> PingAsync(IPEndPoint endpoint, CancellationToken cancellationToken = default) {
		// The answer names the node at the endpoint
		Guard.ArgumentNotNull(endpoint, nameof(endpoint));
		CheckOpen();
		var response = await SendRequestAsync<KademliaPingResponse>(endpoint, null, new KademliaPingRequest(), cancellationToken);
		return new KademliaContact(response.SenderID, endpoint);
	}

	/// <summary>
	/// Publishes a key-value pair. The node holds a copy of the value as its own pair, stores it at the k closest nodes to the key and republishes it
	/// every <see cref="KademliaSettings.OriginatorRepublishInterval"/> until it is removed from <see cref="OriginatorStorage"/>.
	/// </summary>
	/// <returns>The nodes that stored the pair, which is none when the node knows no other node.</returns>
	public async Task<KademliaContact[]> StoreAsync(KademliaID key, byte[] value, CancellationToken cancellationToken = default) {
		// The node holds a copy of what it publishes, so the caller's array stays the caller's, and it serves the pair and republishes it
		Guard.ArgumentNotNull(value, nameof(value));
		Guard.Argument(value.Length <= Settings.MaxValueLength, nameof(value),
			$"The value is {value.Length} bytes long, more than the {Settings.MaxValueLength} allowed");
		CheckOpen();
		value = value.AsSpan().ToArray();
		var now = Now;
		var published = new KademliaStoredValue(key, value, now, now + Settings.ValueLifetime);
		bool isChange;
		using (OriginatorStorage.EnterWriteScope()) {
			isChange = !OriginatorStorage.TryGet(key, out var held) || !held.Value.AsSpan().SequenceEqual(value);
			OriginatorStorage.Set(published);
		}
		if (isChange)
			NotifyValueStored(OriginatorStorage, published);

		// The pair is stored at the k closest nodes to its key
		var lookup = await LookupAsync(key, false, cancellationToken);
		return await StoreAtAsync(lookup.Closest, key, value, Settings.ValueLifetime, false, cancellationToken);
	}

	/// <summary>
	/// Finds the value of <paramref name="key"/>, in this node's storages or else by a value lookup, which leaves a cached copy at the closest node
	/// that answered without the value.
	/// </summary>
	/// <returns>A copy of the value, or null when neither this node nor any node the lookup reached holds a value that the node accepts.</returns>
	public async Task<byte[]> FindValueAsync(KademliaID key, CancellationToken cancellationToken = default) {
		// A value this node holds needs no lookup, and the caller gets a copy of it
		CheckOpen();
		var held = GetHeldValue(key);
		if (held is not null)
			return held.AsSpan().ToArray();

		// Otherwise a value lookup asks ever closer nodes
		var lookup = await LookupAsync(key, true, cancellationToken);
		if (lookup.Value is null)
			return null;

		// The closest node that answered without the value caches it, for a lifetime that halves for every node found closer to the key
		var cacheLifetime = TimeSpan.FromTicks(Settings.ValueLifetime.Ticks >> Math.Min(lookup.Separation, 62));
		if (lookup.CacheTarget is not null && cacheLifetime >= TimeSpan.FromSeconds(1))
			await StoreAtAsync([lookup.CacheTarget], key, lookup.Value, cacheLifetime, true, cancellationToken);
		return lookup.Value;
	}

	/// <summary>Finds the k nodes closest to <paramref name="target"/> that answer, by a node lookup.</summary>
	public async Task<KademliaContact[]> FindNodeAsync(KademliaID target, CancellationToken cancellationToken = default) {
		// The lookup's shortlist is the answer
		CheckOpen();
		return (await LookupAsync(target, false, cancellationToken)).Closest;
	}

	// The paper's node lookup, which finds the k closest nodes to the target that answer, or for a value lookup stops at the first node that returns
	// a value the node accepts for the target
	private async Task<LookupResult> LookupAsync(KademliaID target, bool findValue, CancellationToken cancellationToken) {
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
						var valueResponse = await SendRequestAsync<KademliaFindValueResponse>(contact.Endpoint, contact.ID,
							new KademliaFindValueRequest { Key = target }, cancellationToken);
						answer = new LookupAnswer(contact, valueResponse.Contacts, valueResponse.Value);
					} else {
						var nodeResponse = await SendRequestAsync<KademliaFindNodeResponse>(contact.Endpoint, contact.ID,
							new KademliaFindNodeRequest { Target = target }, cancellationToken);
						answer = new LookupAnswer(contact, nodeResponse.Contacts, null);
					}

					// An answer that names more than the k contacts asked for breaks the protocol, as does a value beyond the node's limit or one its
					// validator refuses, and each counts against its sender
					string refusal = null;
					if (answer.Contacts.Length > Settings.BucketCapacity)
						refusal = $"named {answer.Contacts.Length} contacts, more than the {Settings.BucketCapacity} asked for";
					else if (answer.Value?.Length > Settings.MaxValueLength)
						refusal = $"returned a value of {answer.Value.Length} bytes, more than the {Settings.MaxValueLength} allowed";
					else if (answer.Value is not null && AskValidator(x => x.ValidateFoundValue(contact, target, answer.Value)) is { IsFailure: true } verdict)
						refusal = $"returned a value that was refused: {verdict.ErrorMessages.ToDelimittedString("; ")}";
					if (refusal is null)
						return answer;
					RoutingTable.RecordFailure(contact);
					throw new ProtocolException($"{contact} {refusal}");
				} catch (Exception error) when (!cancellationToken.IsCancellationRequested) {
					_logger.Debug($"{contact} failed a lookup of {target}: {error.Message}");
					return new LookupAnswer(contact, null, null);
				}
			}));
			cancellationToken.ThrowIfCancellationRequested();
			CheckOpen();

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

			// A round that brings no closer contact widens the next round to all of the k closest not yet asked. The distance to beat is that of the
			// closest contact that has not failed, so a lookup whose closest contact fails narrows again once a round brings a closer one than the rest.
			var roundDistance = known.Values.Where(x => !failed.Contains(x.ID)).Select(x => x.ID ^ target).DefaultIfEmpty(KademliaID.Max).Min();
			widen = roundDistance >= closestDistance;
			closestDistance = roundDistance;
		}
	}

	// Sends a STORE of the pair to every contact at once and returns those that stored it, as a contact that fails only counts against itself
	private async Task<KademliaContact[]> StoreAtAsync(IEnumerable<KademliaContact> contacts, KademliaID key, byte[] value, TimeSpan lifetime, bool isCached,
		CancellationToken cancellationToken) {
		// Each contact answers for itself
		var storers = await Task.WhenAll(contacts.Select(async contact => {
			try {
				// A contact may decline the pair
				var request = new KademliaStoreRequest { Key = key, Value = value, Lifetime = lifetime, IsCached = isCached };
				var response = await SendRequestAsync<KademliaStoreResponse>(contact.Endpoint, contact.ID, request, cancellationToken);
				return response.Stored ? contact : null;
			} catch (Exception error) when (!cancellationToken.IsCancellationRequested) {
				_logger.Debug($"{contact} did not store {key}: {error.Message}");
				return null;
			}
		}));
		cancellationToken.ThrowIfCancellationRequested();
		CheckOpen();
		return storers.Where(x => x is not null).ToArray();
	}

	#region Inner Types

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
