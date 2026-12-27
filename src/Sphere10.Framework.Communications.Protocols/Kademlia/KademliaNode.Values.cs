// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications.Protocols;

// The pairs the node holds, with its three storages, the validator that decides what enters them, the events that tell of their changes and the
// republication and expiry that keep them current.
public sealed partial class KademliaNode {
	/// <summary>
	/// Raised when the node has put a new pair, or another value for a key, into one of its storages, with that storage and the pair. A pair whose
	/// value did not change, such as one that a republication renewed, raises nothing. The node raises the event after the change and outside the
	/// storage's lock, on the thread that made the change, and a subscriber that throws is logged and affects nothing else.
	/// </summary>
	/// <remarks>Only the node's own changes are raised. A change that the application makes to a storage directly raises nothing.</remarks>
	public event EventHandlerEx<IKademliaStorage, KademliaStoredValue> ValueStored;

	/// <summary>
	/// Raised when the node has removed an expired copy from its replica or cache storage, with that storage and the pair that was removed. It is
	/// raised as <see cref="ValueStored"/> is.
	/// </summary>
	public event EventHandlerEx<IKademliaStorage, KademliaStoredValue> ValueRemoved;

	private readonly IKademliaValueValidator _valueValidator;

	/// <summary>The pairs this node published.</summary>
	public IKademliaStorage OriginatorStorage { get; }

	/// <summary>The pairs other nodes stored at this node.</summary>
	public IKademliaStorage ReplicaStorage { get; }

	/// <summary>The copies that lookups left at this node.</summary>
	public IKademliaStorage CacheStorage { get; }

	/// <summary>
	/// Republishes the pairs that are due, <see cref="KademliaSettings.RepublishParallelism"/> of them at a time. A pair another node stored here is
	/// due <see cref="KademliaSettings.RepublishInterval"/> after it was last stored or republished, and goes out with what remains of its lifetime. A
	/// pair this node published is due <see cref="KademliaSettings.OriginatorRepublishInterval"/> after its last publication, and goes out with a
	/// renewed lifetime.
	/// </summary>
	/// <remarks>Each pair is read again when its turn comes, and a pair that a STORE or the application replaced meanwhile keeps its replacement.</remarks>
	public async Task RepublishAsync(CancellationToken cancellationToken = default) {
		// The pairs that look due in one snapshot of each storage are the work, of which a limited number runs at once
		CheckOpen();
		var now = Now;
		var due = ReplicaStorage.GetAll()
			.Where(x => x.ExpiresOn > now && now - x.StoredOn >= Settings.RepublishInterval)
			.Select(x => (x.Key, IsOwn: false))
			.Concat(OriginatorStorage.GetAll().Where(x => now - x.StoredOn >= Settings.OriginatorRepublishInterval).Select(x => (x.Key, IsOwn: true)));
		var options = new ParallelOptions { MaxDegreeOfParallelism = Settings.RepublishParallelism, CancellationToken = cancellationToken };
		await Parallel.ForEachAsync(due, options, async (pair, token) => {
			if (pair.IsOwn) {
				// The node's own pair lives another full lifetime from its republication, unless the application replaced or removed it meanwhile. It is
				// claimed in one write scope, so two republications never send the same pair.
				KademliaStoredValue published;
				using (OriginatorStorage.EnterWriteScope()) {
					var claimedOn = Now;
					if (!OriginatorStorage.TryGet(pair.Key, out published) || claimedOn - published.StoredOn < Settings.OriginatorRepublishInterval)
						return;
					OriginatorStorage.Set(published with { StoredOn = claimedOn, ExpiresOn = claimedOn + Settings.ValueLifetime });
				}
				var ownLookup = await LookupAsync(pair.Key, false, token);
				await StoreAtAsync(ownLookup.Closest, pair.Key, published.Value, Settings.ValueLifetime, false, token);
				return;
			}

			// A replica goes to the k closest nodes, and one stored again within the republish interval is left to wait, as its storer sent it on
			var readOn = Now;
			if (!ReplicaStorage.TryGet(pair.Key, out var replica) || replica.ExpiresOn <= readOn || readOn - replica.StoredOn < Settings.RepublishInterval)
				return;
			var lookup = await LookupAsync(pair.Key, false, token);
			await StoreAtAsync(lookup.Closest, pair.Key, replica.Value, replica.ExpiresOn - Now, false, token);

			// The replica then waits another interval, unless a STORE or the application replaced or renewed it while it was sent
			using (ReplicaStorage.EnterWriteScope())
				if (ReplicaStorage.TryGet(pair.Key, out var held) && held.StoredOn == replica.StoredOn && held.ExpiresOn == replica.ExpiresOn
					&& held.Value.AsSpan().SequenceEqual(replica.Value))
					ReplicaStorage.Set(held with { StoredOn = Now });
		});
	}

	/// <summary>
	/// Removes the replicas and cached copies whose lifetime has ended. The pairs this node published stay until they are removed from
	/// <see cref="OriginatorStorage"/>, as the node renews their lifetime.
	/// </summary>
	public void ExpireValues() {
		// Each storage is read and cleared of its expired copies in one write scope, so a copy stored again meanwhile is not removed
		CheckOpen();
		var now = Now;
		foreach (var storage in new[] { ReplicaStorage, CacheStorage }) {
			KademliaStoredValue[] expired;
			using (storage.EnterWriteScope()) {
				expired = storage.GetAll().Where(x => x.ExpiresOn <= now).ToArray();
				foreach (var copy in expired)
					storage.Remove(copy.Key);
			}

			// Subscribers hear of the removals once the storage's scope has closed
			foreach (var copy in expired)
				NotifyValueRemoved(storage, copy);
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

	// Asks the node's validator, if it has one, for its verdict on a value. A validator that throws refuses the value, so its failure neither leaves
	// a STORE unanswered nor lets a value through unchecked.
	private Result AskValidator(Func<IKademliaValueValidator, Result> question) {
		// A node without a validator accepts every value
		if (_valueValidator is null)
			return Result.Success;
		try {
			// A validator that returns nothing has refused nothing
			return question(_valueValidator) ?? Result.Success;
		} catch (Exception error) {
			return Result.Error($"The validator failed: {error.Message}");
		}
	}

	// Tells the subscribers that a storage holds a new pair or another value for a key
	private void NotifyValueStored(IKademliaStorage storage, KademliaStoredValue pair) => NotifyValueChange(ValueStored, storage, pair);

	// Tells the subscribers that an expired copy left a storage
	private void NotifyValueRemoved(IKademliaStorage storage, KademliaStoredValue pair) => NotifyValueChange(ValueRemoved, storage, pair);

	// Calls each subscriber on its own, so that one subscriber's failure reaches neither the others nor the request or run that changed the storage
	private void NotifyValueChange(EventHandlerEx<IKademliaStorage, KademliaStoredValue> subscribers, IKademliaStorage storage, KademliaStoredValue pair) {
		// An event without subscribers has no list
		if (subscribers is null)
			return;
		foreach (EventHandlerEx<IKademliaStorage, KademliaStoredValue> subscriber in subscribers.GetInvocationList())
			Tools.Exceptions.Execute(() => subscriber(storage, pair),
				error => Tools.Exceptions.ExecuteIgnoringException(() => _logger.Exception(error, $"A subscriber to the pairs of Kademlia node {ID} failed")));
	}
}
