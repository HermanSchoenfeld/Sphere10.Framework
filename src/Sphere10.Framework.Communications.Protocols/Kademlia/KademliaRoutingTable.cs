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

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// A Kademlia node's routing table, which keeps up to k contacts in each bucket of a binary tree of identifier ranges.
/// </summary>
/// <remarks>
/// <para>The table starts with one bucket that covers every identifier. A full bucket splits in two when its range contains the node's own ID, or
/// when its depth is not a multiple of <see cref="KademliaSettings.DigitBits"/>, which is the rule of the paper's accelerated lookups. The depth is
/// the length of the bucket's prefix, as the paper defines it.</para>
/// <para>A contact for a full bucket that cannot split waits among the bucket's replacements, the most recently seen first, and <see cref="Add"/>
/// names the bucket's least recently seen contact so the node can check that it still answers. A contact that fails
/// <see cref="KademliaSettings.EvictionLimit"/> requests in a row is stale, and the newest replacement takes its place as soon as there is one.
/// Without a replacement a stale contact stays, as the paper advises, so a node whose own network fails keeps its table.
/// <see cref="GetClosestAnsweringContacts"/> leaves out every contact whose last request failed, so a node does not name contacts that stopped
/// answering to its peers.</para>
/// <para>A contact enters the table only once it has answered a request of the node, so a request whose source address or identifier was forged adds
/// nothing. <see cref="Add"/> returns <see cref="KademliaContactAdmission.Unverified"/> for a contact that only sent a request, and the node checks it
/// with a ping. An identifier keeps its endpoint while its contact answers, so no node can take another's place by sending its identifier from
/// elsewhere. Once a request to the contact has failed, another endpoint that answers for the identifier takes its place, so a node whose address
/// changed is not shut out.</para>
/// </remarks>
public sealed class KademliaRoutingTable : SynchronizedObject {
	/// <summary>
	/// Raised when a contact has entered a bucket, with that contact. The table raises it after the change and outside its lock, on the thread
	/// that made the change, so a subscriber reads the table's state from the table and does not rebuild it from the order of the events.
	/// </summary>
	public event EventHandlerEx<KademliaContact> ContactAdded;

	/// <summary>
	/// Raised when a contact has left a bucket because another took its place, with the contact that left. It is raised as
	/// <see cref="ContactAdded"/> is, which follows it for the contact that took the place.
	/// </summary>
	public event EventHandlerEx<KademliaContact> ContactRemoved;

	private readonly KademliaSettings _settings;
	private readonly TimeProvider _timeProvider;
	private readonly List<Bucket> _buckets;

	/// <summary>Creates the table of the node <paramref name="ownID"/>, with one empty bucket that covers every identifier.</summary>
	public KademliaRoutingTable(KademliaID ownID, KademliaSettings settings, TimeProvider timeProvider) {
		// The first bucket covers the whole identifier space
		Guard.ArgumentNotNull(settings, nameof(settings));
		Guard.ArgumentNotNull(timeProvider, nameof(timeProvider));
		settings.Validate();
		OwnID = ownID;
		_settings = settings;
		_timeProvider = timeProvider;
		_buckets = [new Bucket(default, 0, Now)];
	}

	/// <summary>The identifier of the node that owns the table.</summary>
	public KademliaID OwnID { get; }

	/// <summary>The number of contacts in the buckets, not counting replacements.</summary>
	public int Count {
		get {
			// The buckets are counted under one lock
			using (EnterReadScope())
				return _buckets.Sum(x => x.Entries.Count);
		}
	}

	/// <summary>A snapshot of the contacts in the buckets, not counting replacements, in no particular order.</summary>
	public KademliaContact[] Contacts {
		get {
			// The contacts are copied under one lock
			using (EnterReadScope())
				return _buckets.SelectMany(x => x.Entries).Select(x => x.Contact).ToArray();
		}
	}

	/// <summary>A snapshot of the buckets, ordered by prefix.</summary>
	public KademliaBucket[] Buckets {
		get {
			// The buckets are copied under one lock
			using (EnterReadScope())
				return _buckets
					.Select(x => new KademliaBucket(x.Prefix, x.Depth, x.Entries.Select(e => e.Contact).ToArray(), x.Replacements.ToArray(), x.LastLookup))
					.ToArray();
		}
	}

	private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

	/// <summary>
	/// Records that <paramref name="contact"/> was seen, which adds an answering contact to its bucket, splits a full bucket where the rules allow or
	/// keeps the contact as a replacement.
	/// </summary>
	/// <param name="contact">The contact that sent a message.</param>
	/// <param name="answered">Whether the contact answered a request of the node, which proves its endpoint, rather than only sending a request.</param>
	/// <param name="leastRecentlySeen">For <see cref="KademliaContactAdmission.Pending"/> the bucket's least recently seen contact, which the node should
	/// ping, otherwise null.</param>
	public KademliaContactAdmission Add(KademliaContact contact, bool answered, out KademliaContact leastRecentlySeen) {
		// The node itself never enters its table
		Guard.ArgumentNotNull(contact, nameof(contact));
		leastRecentlySeen = null;
		if (contact.ID == OwnID)
			return KademliaContactAdmission.Refused;
		KademliaContactAdmission? admission = null;
		KademliaContact removed = null;
		var entered = false;
		using (EnterWriteScope()) {
			while (admission is null) {
				var bucket = _buckets.First(x => x.Covers(contact.ID));
				var known = bucket.Entries.Find(x => x.Contact.ID == contact.ID);
				if (known is not null && known.Contact.Endpoint.Equals(contact.Endpoint)) {
					// A known contact at its endpoint becomes the most recently seen, and an answer clears its failures
					bucket.Entries.Remove(known);
					bucket.Entries.Add(known);
					if (answered)
						known.Failures = 0;
					admission = KademliaContactAdmission.Updated;
				} else if (known is not null && known.Failures == 0) {
					// Another endpoint never takes the place of a contact that still answers
					admission = KademliaContactAdmission.Refused;
				} else if (!answered) {
					// A contact the table does not hold, or holds at another endpoint, enters only once it has answered
					admission = KademliaContactAdmission.Unverified;
				} else if (known is not null) {
					// An endpoint that answered takes the place of the failing contact with its identifier
					bucket.Entries.Remove(known);
					bucket.Entries.Add(new Entry(contact));
					removed = known.Contact;
					entered = true;
					admission = KademliaContactAdmission.Updated;
				} else if (bucket.Entries.Count < _settings.BucketCapacity) {
					// A bucket with room takes the contact
					bucket.Replacements.RemoveAll(x => x.ID == contact.ID);
					bucket.Entries.Add(new Entry(contact));
					entered = true;
					admission = KademliaContactAdmission.Added;
				} else if (bucket.Depth < KademliaID.BitLength && (bucket.Covers(OwnID) || bucket.Depth % _settings.DigitBits != 0)) {
					// A full bucket splits when it covers the node's own ID or its depth is not a multiple of b, and the contact is placed again
					var index = _buckets.IndexOf(bucket);
					var low = new Bucket(bucket.Prefix, bucket.Depth + 1, bucket.LastLookup);
					var high = new Bucket(bucket.Prefix.WithBitSet(bucket.Depth), bucket.Depth + 1, bucket.LastLookup);
					foreach (var entry in bucket.Entries)
						(high.Covers(entry.Contact.ID) ? high : low).Entries.Add(entry);
					foreach (var replacement in bucket.Replacements)
						(high.Covers(replacement.ID) ? high : low).Replacements.Add(replacement);
					_buckets[index] = low;
					_buckets.Insert(index + 1, high);
				} else if (bucket.Entries.Find(x => x.Failures >= _settings.EvictionLimit) is { } stale) {
					// A stale contact gives its place to the new one
					bucket.Entries.Remove(stale);
					bucket.Replacements.RemoveAll(x => x.ID == contact.ID);
					bucket.Entries.Add(new Entry(contact));
					removed = stale.Contact;
					entered = true;
					admission = KademliaContactAdmission.Added;
				} else {
					// Otherwise the contact waits as the newest replacement, and the least recently seen contact should prove that it still answers
					bucket.Replacements.RemoveAll(x => x.ID == contact.ID);
					bucket.Replacements.Insert(0, contact);
					if (bucket.Replacements.Count > _settings.BucketCapacity)
						bucket.Replacements.RemoveAt(bucket.Replacements.Count - 1);
					leastRecentlySeen = bucket.Entries[0].Contact;
					admission = KademliaContactAdmission.Pending;
				}
			}
		}

		// Subscribers hear of the contacts that left and entered the buckets once the table's lock is released
		if (removed is not null)
			NotifyContactRemoved(removed);
		if (entered)
			NotifyContactAdded(contact);
		return admission.Value;
	}

	/// <summary>
	/// Records that a request to <paramref name="contact"/> failed. A contact that fails <see cref="KademliaSettings.EvictionLimit"/> requests in a row is
	/// stale, and the newest replacement takes its place if its bucket has one.
	/// </summary>
	/// <remarks>A failure counts only against the contact the table holds at that endpoint, so a request to another endpoint that claims the identifier
	/// costs the contact nothing.</remarks>
	public void RecordFailure(KademliaContact contact) {
		// Only a contact in a bucket counts its failures
		Guard.ArgumentNotNull(contact, nameof(contact));
		KademliaContact replacement = null;
		using (EnterWriteScope()) {
			var bucket = _buckets.First(x => x.Covers(contact.ID));
			var entry = bucket.Entries.Find(x => x.Contact.Equals(contact));
			if (entry is null)
				return;
			entry.Failures++;

			// A stale contact is replaced only when a replacement exists
			if (entry.Failures >= _settings.EvictionLimit && bucket.Replacements.Count > 0) {
				replacement = bucket.Replacements[0];
				bucket.Entries.Remove(entry);
				bucket.Entries.Add(new Entry(replacement));
				bucket.Replacements.RemoveAt(0);
			}
		}

		// Subscribers hear of the replacement once the table's lock is released
		if (replacement is not null) {
			NotifyContactRemoved(contact);
			NotifyContactAdded(replacement);
		}
	}

	/// <summary>The contacts closest to <paramref name="target"/> by XOR distance, the closest first.</summary>
	/// <param name="target">The identifier to measure from.</param>
	/// <param name="count">The most contacts to return.</param>
	/// <param name="excludedID">An identifier to leave out, such as that of the node that asked.</param>
	public KademliaContact[] GetClosestContacts(KademliaID target, int count, KademliaID? excludedID = null)
		=> GetClosest(target, count, excludedID, false);

	/// <summary>
	/// The contacts closest to <paramref name="target"/> by XOR distance whose last request did not fail, the closest first, which are the contacts a
	/// node names to its peers. A contact whose last request failed stays in the table, where its node keeps asking it until it is stale, and is named
	/// again once it is seen.
	/// </summary>
	/// <param name="target">The identifier to measure from.</param>
	/// <param name="count">The most contacts to return.</param>
	/// <param name="excludedID">An identifier to leave out, such as that of the node that asked.</param>
	public KademliaContact[] GetClosestAnsweringContacts(KademliaID target, int count, KademliaID? excludedID = null)
		=> GetClosest(target, count, excludedID, true);

	/// <summary>Records that a lookup targeted <paramref name="target"/>, which postpones the refresh of the bucket that covers it.</summary>
	public void RecordLookup(KademliaID target) {
		// The bucket covering the target restarts its refresh interval
		using (EnterWriteScope())
			_buckets.First(x => x.Covers(target)).LastLookup = Now;
	}

	// The contacts closest to the target, other than the excluded identifier and, when asked, other than those whose last request failed
	private KademliaContact[] GetClosest(KademliaID target, int count, KademliaID? excludedID, bool answeringOnly) {
		// Every bucket's contacts are ordered by their distance to the target
		Guard.ArgumentInRange(count, 0, int.MaxValue, nameof(count));
		using (EnterReadScope())
			return _buckets
				.SelectMany(x => x.Entries)
				.Where(x => x.Contact.ID != excludedID && (!answeringOnly || x.Failures == 0))
				.Select(x => x.Contact)
				.OrderBy(x => x.ID ^ target)
				.Take(count)
				.ToArray();
	}

	// Tells the subscribers that a contact entered a bucket
	private void NotifyContactAdded(KademliaContact contact) => Notify(ContactAdded, contact);

	// Tells the subscribers that a contact left a bucket
	private void NotifyContactRemoved(KademliaContact contact) => Notify(ContactRemoved, contact);

	// Calls each subscriber on its own, so that one subscriber's failure reaches neither the others nor the request that changed the table
	private static void Notify(EventHandlerEx<KademliaContact> subscribers, KademliaContact contact) {
		// An event without subscribers has no list
		if (subscribers is null)
			return;
		foreach (EventHandlerEx<KademliaContact> subscriber in subscribers.GetInvocationList())
			Tools.Exceptions.Execute(() => subscriber(contact),
				error => Tools.Exceptions.ExecuteIgnoringException(() => SystemLog.Logger.Exception(error, "A subscriber of a Kademlia routing table failed.")));
	}

	#region Inner Types

	/// <summary>A bucket's mutable state, which the table's lock guards.</summary>
	private sealed class Bucket {
		/// <summary>Creates an empty bucket for the identifiers that start with the first <paramref name="depth"/> bits of <paramref name="prefix"/>.</summary>
		public Bucket(KademliaID prefix, int depth, DateTime lastLookup) {
			// A new bucket has no contacts and no replacements
			Prefix = prefix;
			Depth = depth;
			LastLookup = lastLookup;
			Entries = [];
			Replacements = [];
		}

		/// <summary>The identifier whose first <see cref="Depth"/> bits are the bucket's prefix and whose other bits are zero.</summary>
		public KademliaID Prefix { get; }

		/// <summary>The length of the prefix.</summary>
		public int Depth { get; }

		/// <summary>The contacts, the least recently seen first.</summary>
		public List<Entry> Entries { get; }

		/// <summary>The contacts waiting for a stale contact's place, the most recently seen first.</summary>
		public List<KademliaContact> Replacements { get; }

		/// <summary>When a lookup last targeted the bucket's range.</summary>
		public DateTime LastLookup { get; set; }

		/// <summary>Whether <paramref name="id"/> is in the bucket's range.</summary>
		public bool Covers(KademliaID id) => id.SharedPrefixLength(Prefix) >= Depth;
	}

	/// <summary>A contact in a bucket and the requests to it that failed in a row.</summary>
	private sealed class Entry {
		/// <summary>Creates the entry of a contact that has not failed.</summary>
		public Entry(KademliaContact contact) => Contact = contact;

		/// <summary>The contact.</summary>
		public KademliaContact Contact { get; }

		/// <summary>The requests to the contact that failed since it was last seen.</summary>
		public int Failures { get; set; }
	}

	#endregion
}
