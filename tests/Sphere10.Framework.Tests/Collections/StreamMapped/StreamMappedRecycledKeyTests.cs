// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Tests that stream-mapped dictionaries and hash sets find each key after their keys changed places in recycled slots. A removed
/// record leaves its key in its slot, and the next record in that slot must not remove the key from the record that has it now.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class StreamMappedRecycledKeyTests {
	private const int ClusterSize = 64;

	/// <summary>Verifies that keys which are removed and added again in the same order are all found, at once and after a reopen.</summary>
	[Test]
	public void DictionaryFindsKeysThatChangedPlaces(
		[Values(StreamMappedDictionaryImplementation.ConstantLengthKeyBased, StreamMappedDictionaryImplementation.KeyValueListBased)] StreamMappedDictionaryImplementation implementation,
		[Values] bool merkleized,
		[Values(2, 3, 10)] int keys
	) {
		// The slot that was freed last is used first, so the keys get the slots in the opposite order
		using var stream = new MemoryStream();
		var expected = Enumerable.Range(1, keys).ToDictionary(key => (long)key, key => key * 100L + 1);
		using (var dictionary = OpenDictionary(stream, implementation, merkleized)) {
			foreach (var key in expected.Keys)
				dictionary.Add(key, key * 100);
			foreach (var key in expected.Keys)
				Assert.That(dictionary.Remove(key), Is.True);
			foreach (var (key, value) in expected)
				dictionary.Add(key, value);
			AssertHolds(dictionary, expected);
		}
		using var reopened = OpenDictionary(stream, implementation, merkleized);
		AssertHolds(reopened, expected);
	}

	/// <summary>Verifies that a key which changed places is still unique, so it can be neither added again nor assigned in a second record.</summary>
	[Test]
	public void DictionaryKeepsKeysThatChangedPlacesUnique(
		[Values(StreamMappedDictionaryImplementation.ConstantLengthKeyBased, StreamMappedDictionaryImplementation.KeyValueListBased)] StreamMappedDictionaryImplementation implementation,
		[Values] bool reopen
	) {
		// Both keys were added again, in each other's slot
		using var stream = new MemoryStream();
		var dictionary = OpenDictionary(stream, implementation, false);
		try {
			dictionary.Add(1, 100);
			dictionary.Add(2, 200);
			dictionary.Remove(1);
			dictionary.Remove(2);
			dictionary.Add(1, 101);
			dictionary.Add(2, 201);
			if (reopen) {
				dictionary.Dispose();
				dictionary = OpenDictionary(stream, implementation, false);
			}

			// An add is refused, and an assignment writes over the record that has the key
			Assert.That(() => dictionary.Add(1, 102), Throws.InstanceOf<KeyNotFoundException>());
			dictionary[1] = 103;
			AssertHolds(dictionary, new Dictionary<long, long> { [1] = 103, [2] = 201 });
		} finally {
			dictionary.Dispose();
		}
	}

	/// <summary>Verifies that a dictionary holds what a dictionary in memory holds while a few keys move between recycled slots.</summary>
	[Test]
	public void DictionaryMatchesADictionaryInMemory(
		[Values(StreamMappedDictionaryImplementation.ConstantLengthKeyBased, StreamMappedDictionaryImplementation.KeyValueListBased)] StreamMappedDictionaryImplementation implementation,
		[Values] bool merkleized
	) {
		// So few keys meet their old slots again and again
		const int keys = 12;
		var random = new Random(31337);
		var expected = new Dictionary<long, long>();
		using var stream = new MemoryStream();
		for (var session = 0; session < 5; session++) {
			using var dictionary = OpenDictionary(stream, implementation, merkleized);
			AssertHolds(dictionary, expected);
			for (var step = 0; step < 200; step++) {
				var key = random.Next(keys);
				if (random.Next(5) == 0) {
					expected[key] = step;
					dictionary[key] = step;
				} else if (expected.Remove(key)) {
					Assert.That(dictionary.Remove(key), Is.True, $"Key {key} must be found in session {session}, step {step}");
				} else {
					expected.Add(key, step);
					dictionary.Add(key, step);
				}
			}
			AssertHolds(dictionary, expected);
		}
	}

	/// <summary>Verifies that items which are removed and added again in the same order are all found and stay unique, at once and after a reopen.</summary>
	[Test]
	public void HashSetFindsItemsThatChangedPlaces([Values] bool merkleized, [Values(2, 3, 10)] int count) {
		// The set keeps the digest of each item as its key
		using var stream = new MemoryStream();
		var items = Enumerable.Range(1, count).Select(number => $"item {number}").ToArray();
		using (var set = OpenHashSet(stream, merkleized)) {
			foreach (var item in items)
				Assert.That(set.Add(item), Is.True);
			foreach (var item in items)
				Assert.That(set.Remove(item), Is.True);
			foreach (var item in items)
				Assert.That(set.Add(item), Is.True);
			AssertHolds(set, items);
		}
		using var reopened = OpenHashSet(stream, merkleized);
		AssertHolds(reopened, items);
	}

	#region Auxiliary methods

	// Creates a dictionary of numbers in an empty stream, or opens the one the stream already holds
	private static IStreamMappedDictionary<long, long> OpenDictionary(Stream stream, StreamMappedDictionaryImplementation implementation, bool merkleized) {
		// The checksums of the key-value list clash, so that its index has to tell the keys apart
		var serializer = PrimitiveSerializer<long>.Instance;
		var checksummer = new ActionChecksum<long>(key => (int)(key % 3));
		IStreamMappedDictionary<long, long> dictionary = merkleized
			? new StreamMappedMerkleDictionary<long, long>(stream, ClusterSize, serializer, serializer, checksummer, implementation: implementation)
			: StreamMappedFactory.CreateDictionary(stream, serializer, serializer, checksummer, null, null, ClusterSize, implementation: implementation);
		if (dictionary.RequiresLoad)
			dictionary.Load();
		return dictionary;
	}

	// Creates a set of texts in an empty stream, or opens the one the stream already holds
	private static IStreamMappedHashSet<string> OpenHashSet(Stream stream, bool merkleized) {
		// Both kinds keep their items in a dictionary for constant-length keys
		IStreamMappedHashSet<string> set = merkleized
			? new StreamMappedMerkleHashSet<string>(stream, ClusterSize, ItemSerializer<string>.Default)
			: StreamMappedFactory.CreateHashSet(stream, ClusterSize, ItemSerializer<string>.Default, CHF.SHA2_256);
		if (set.RequiresLoad)
			set.Load();
		return set;
	}

	// Asserts that a dictionary has exactly the expected records and finds each one by its key
	private static void AssertHolds(IStreamMappedDictionary<long, long> dictionary, Dictionary<long, long> expected) {
		// The records are enumerated by slot, and a key is looked up in the index
		Assert.That(dictionary, Is.EquivalentTo(expected));
		Assert.That(expected.Keys.Where(key => !dictionary.ContainsKey(key)), Is.Empty, "Each key must be found in the index");
		Assert.That(expected.Keys.Select(key => dictionary[key]), Is.EqualTo(expected.Values));
		foreach (var key in expected.Keys) {
			Assert.That(dictionary.TryFindKey(key, out var slot), Is.True);
			Assert.That(dictionary.ReadKey(slot), Is.EqualTo(key), "The index must name the slot that holds the key");
		}
	}

	// Asserts that a set has exactly the expected items, finds each one and refuses it a second time
	private static void AssertHolds(IStreamMappedHashSet<string> set, string[] expected) {
		// A missing key would let the set take an item twice
		Assert.That(set, Is.EquivalentTo(expected));
		Assert.That(expected.Where(item => !set.Contains(item)), Is.Empty, "Each item must be found in the index");
		Assert.That(expected.Where(item => ((ISet<string>)set).Add(item)), Is.Empty, "No item can be added twice");
		Assert.That(set, Has.Count.EqualTo(expected.Length));
	}

	#endregion
}
