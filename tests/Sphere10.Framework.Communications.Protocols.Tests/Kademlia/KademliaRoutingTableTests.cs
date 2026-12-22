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
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>Tests bucket splitting, delayed eviction and closest-contact ordering in <see cref="KademliaRoutingTable"/>.</summary>
/// <remarks>The table belongs to the zero identifier, so the identifiers starting with bit 1 form the half that excludes it.</remarks>
[TestFixture]
public class KademliaRoutingTableTests {
	// The identifiers that start 10000, whose bucket at depth 5 excludes the zero identifier and cannot split, as 5 is a multiple of b
	private static readonly KademliaID FarPrefix = default(KademliaID).WithBitSet(0);

	/// <summary>A bucket holds k contacts, and a known contact moves to the tail.</summary>
	[Test]
	public void KnownContactBecomesTheMostRecentlySeen() {
		// Twenty contacts fill the first bucket
		var table = new KademliaRoutingTable(default, KademliaSettings.Default, TimeProvider.System);
		var contacts = Enumerable.Range(0, 20).Select(x => Contact(KademliaID.Random(), x)).ToArray();
		foreach (var contact in contacts)
			Assert.That(table.Add(contact, out _), Is.EqualTo(KademliaContactAdmission.Added));
		Assert.That(table.Buckets, Has.Length.EqualTo(1));

		// Seeing the first contact again moves it to the tail
		Assert.That(table.Add(contacts[0], out _), Is.EqualTo(KademliaContactAdmission.Updated));
		Assert.That(table.Buckets[0].Contacts.Last(), Is.EqualTo(contacts[0]));
		Assert.That(table.Count, Is.EqualTo(20));
	}

	/// <summary>The node's own identifier and a known identifier at another endpoint are refused.</summary>
	[Test]
	public void OwnAndConflictingIdentifiersAreRefused() {
		// The table keeps the endpoint an identifier was first seen at
		var table = new KademliaRoutingTable(default, KademliaSettings.Default, TimeProvider.System);
		var contact = Contact(KademliaID.Random(), 1);
		Assert.That(table.Add(contact, out _), Is.EqualTo(KademliaContactAdmission.Added));
		Assert.That(table.Add(Contact(contact.ID, 2), out _), Is.EqualTo(KademliaContactAdmission.Refused));
		Assert.That(table.Add(Contact(default, 3), out _), Is.EqualTo(KademliaContactAdmission.Refused));
		Assert.That(table.Count, Is.EqualTo(1));
	}

	/// <summary>A full bucket that covers the node's own identifier splits.</summary>
	[Test]
	public void FullBucketCoveringTheOwnIdentifierSplits() {
		// Contacts that share the own identifier's first five bits keep splitting the own bucket
		var table = new KademliaRoutingTable(default, KademliaSettings.Default, TimeProvider.System);
		var near = default(KademliaID).WithBitSet(5);
		for (var index = 0; index < 40; index++)
			Assert.That(table.Add(Contact(near.RandomWithPrefix(6), index), out _), Is.EqualTo(KademliaContactAdmission.Added));
		Assert.That(table.Count, Is.EqualTo(40));
		Assert.That(table.Buckets.Length, Is.GreaterThan(5));
	}

	/// <summary>A full bucket that excludes the node's own identifier splits only while its depth is not a multiple of b.</summary>
	[Test]
	public void FullFarBucketAtADepthDivisibleByBDoesNotSplit() {
		// Twenty contacts under the far prefix fill one bucket, and the twenty-first must wait
		var table = new KademliaRoutingTable(default, KademliaSettings.Default, TimeProvider.System);
		var contacts = Enumerable.Range(0, 21).Select(x => Contact(FarPrefix.RandomWithPrefix(5), x)).ToArray();
		foreach (var contact in contacts.Take(20))
			Assert.That(table.Add(contact, out _), Is.EqualTo(KademliaContactAdmission.Added));
		Assert.That(table.Add(contacts[20], out var leastRecentlySeen), Is.EqualTo(KademliaContactAdmission.Pending));

		// The far half split from depth 1 to depth 5 and stopped there
		var farBucket = table.Buckets.Single(x => x.Covers(contacts[0].ID));
		Assert.That(farBucket.Depth, Is.EqualTo(5));
		Assert.That(farBucket.Contacts, Has.Length.EqualTo(20));
		Assert.That(farBucket.Replacements, Is.EqualTo(new[] { contacts[20] }));
		Assert.That(leastRecentlySeen, Is.EqualTo(contacts[0]));
	}

	/// <summary>A contact that fails the eviction limit gives its place to the newest replacement.</summary>
	[Test]
	public void StaleContactIsReplacedByTheNewestReplacement() {
		// A full far bucket with two replacements, the second the newest
		var table = new KademliaRoutingTable(default, KademliaSettings.Default, TimeProvider.System);
		var contacts = Enumerable.Range(0, 22).Select(x => Contact(FarPrefix.RandomWithPrefix(5), x)).ToArray();
		foreach (var contact in contacts)
			table.Add(contact, out _);

		// Four failures leave the contact in place and the fifth replaces it
		for (var failure = 0; failure < 4; failure++)
			table.RecordFailure(contacts[0].ID);
		Assert.That(table.Buckets.Single(x => x.Covers(contacts[0].ID)).Contacts, Does.Contain(contacts[0]));
		table.RecordFailure(contacts[0].ID);
		var bucket = table.Buckets.Single(x => x.Covers(contacts[0].ID));
		Assert.That(bucket.Contacts, Does.Not.Contain(contacts[0]));
		Assert.That(bucket.Contacts.Last(), Is.EqualTo(contacts[21]));
		Assert.That(bucket.Replacements, Is.EqualTo(new[] { contacts[20] }));
	}

	/// <summary>A stale contact stays while there is no replacement, then gives its place to the next new contact.</summary>
	[Test]
	public void StaleContactStaysUntilANewContactArrives() {
		// A full far bucket without replacements keeps a contact that failed often
		var table = new KademliaRoutingTable(default, KademliaSettings.Default, TimeProvider.System);
		var contacts = Enumerable.Range(0, 21).Select(x => Contact(FarPrefix.RandomWithPrefix(5), x)).ToArray();
		foreach (var contact in contacts.Take(20))
			table.Add(contact, out _);
		for (var failure = 0; failure < 10; failure++)
			table.RecordFailure(contacts[3].ID);
		Assert.That(table.Count, Is.EqualTo(20));

		// The next contact for the bucket takes the stale contact's place
		Assert.That(table.Add(contacts[20], out _), Is.EqualTo(KademliaContactAdmission.Added));
		var bucket = table.Buckets.Single(x => x.Covers(contacts[0].ID));
		Assert.That(bucket.Contacts, Does.Not.Contain(contacts[3]));
		Assert.That(bucket.Contacts, Does.Contain(contacts[20]));
	}

	/// <summary>The closest contacts are those a brute-force sort by XOR distance gives.</summary>
	[Test]
	public void ClosestContactsMatchABruteForceSort() {
		// A table of random contacts, some of which full buckets keep as replacements
		var table = new KademliaRoutingTable(KademliaID.Random(), KademliaSettings.Default, TimeProvider.System);
		for (var index = 0; index < 300; index++)
			table.Add(Contact(KademliaID.Random(), index), out _);
		var held = table.Buckets.SelectMany(x => x.Contacts).ToArray();

		// Every target gets the twenty contacts nearest to it, without the excluded one
		for (var round = 0; round < 20; round++) {
			var target = KademliaID.Random();
			var expected = held.OrderBy(x => (x.ID ^ target).ToBigInteger()).Take(20).ToArray();
			Assert.That(table.GetClosestContacts(target, 20), Is.EqualTo(expected));
			Assert.That(table.GetClosestContacts(target, 20, expected[0].ID),
				Is.EqualTo(held.Where(x => x != expected[0]).OrderBy(x => (x.ID ^ target).ToBigInteger()).Take(20)));
		}
	}

	/// <summary>
	/// The answering contacts leave out a contact whose last request failed, which stays in the table and is named again once it is seen.
	/// </summary>
	[Test]
	public void AnsweringContactsLeaveOutAContactWhoseLastRequestFailed() {
		// Five contacts, of which the closest to the target fails one request
		var table = new KademliaRoutingTable(default, KademliaSettings.Default, TimeProvider.System);
		var contacts = Enumerable.Range(0, 5).Select(x => Contact(KademliaID.Random(), x)).ToArray();
		foreach (var contact in contacts)
			table.Add(contact, out _);
		var target = KademliaID.Random();
		var byDistance = contacts.OrderBy(x => x.ID ^ target).ToArray();
		table.RecordFailure(byDistance[0].ID);

		// The table still holds the contact, but no longer names it
		Assert.That(table.GetClosestContacts(target, 5), Is.EqualTo(byDistance));
		Assert.That(table.GetClosestAnsweringContacts(target, 5), Is.EqualTo(byDistance.Skip(1)));
		Assert.That(table.GetClosestAnsweringContacts(target, 5, byDistance[1].ID), Is.EqualTo(byDistance.Skip(2)));

		// Seen again, the contact is named again
		Assert.That(table.Add(byDistance[0], out _), Is.EqualTo(KademliaContactAdmission.Updated));
		Assert.That(table.GetClosestAnsweringContacts(target, 5), Is.EqualTo(byDistance));
	}

	// A contact on a distinct loopback port
	private static KademliaContact Contact(KademliaID id, int index) => new(id, new IPEndPoint(IPAddress.Loopback, 10000 + index));
}
