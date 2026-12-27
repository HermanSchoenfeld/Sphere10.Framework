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
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Adds, removes and enumerates the values of a <see cref="CompactLookup{TKey, TValue}"/>, against the pairs a LINQ lookup groups where the changes are random.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class CompactLookupTests {

	/// <summary>Groups the values added under each key, keeping a value added twice, and holds no value for a key never added.</summary>
	[Test]
	public void AddedValuesAreGroupedByKey() {
		// Add values to three keys, one value twice
		var lookup = new CompactLookup<int, long>();
		lookup.Add(1, 10);
		lookup.Add(2, 20);
		lookup.Add(1, 11);
		lookup.Add(3, 30);
		lookup.Add(1, 10);

		// Each key holds its own values, and the counts follow the keys and the values
		Assert.That(Describe(lookup), Is.EqualTo(new[] { "1:10,10,11", "2:20", "3:30" }));
		Assert.That(lookup[4], Is.Empty);
		Assert.That(lookup.Contains(3), Is.True);
		Assert.That(lookup.Contains(4), Is.False);
		Assert.That(lookup.GetValuesCount(1), Is.EqualTo(3));
		Assert.That(lookup.Count, Is.EqualTo(3));
		Assert.That(lookup.ValueCount, Is.EqualTo(5));
	}

	/// <summary>Removes one equal value of a key at a time, drops a key once its last value is removed, and gives the freed entries to the next values added.</summary>
	[Test]
	public void RemoveTakesOneEqualValueAtATime() {
		// Add a value twice and another beside it
		var lookup = new CompactLookup<int, long>(4);
		lookup.Add(1, 10);
		lookup.Add(1, 10);
		lookup.Add(1, 11);

		// Each removal takes one equal value, and a value the key does not hold is not removed
		Assert.That(lookup.Remove(1, 10), Is.True);
		Assert.That(lookup[1], Is.EquivalentTo(new long[] { 10, 11 }));
		Assert.That(lookup.Remove(1, 12), Is.False);
		Assert.That(lookup.Remove(2, 10), Is.False);
		Assert.That(lookup.Remove(1, 10), Is.True);
		Assert.That(lookup.Remove(1, 11), Is.True);
		Assert.That(lookup.Contains(1), Is.False);
		Assert.That(lookup.Count, Is.Zero);
		Assert.That(lookup.ValueCount, Is.Zero);

		// The freed entries take new values without growing the arrays
		for (var i = 0; i < 4; i++)
			lookup.Add(i, i);
		Assert.That(lookup.Capacity, Is.EqualTo(4));
		Assert.That(Describe(lookup), Is.EqualTo(new[] { "0:0", "1:1", "2:2", "3:3" }));
	}

	/// <summary>Groups keys whose hashes share a bucket apart, each with its own values.</summary>
	[Test]
	public void KeysSharingABucketAreGroupedApart() {
		// Every key shares one bucket, and their values are added in turn
		var lookup = new CompactLookup<int, long>(keyComparer: new SameHashComparer());
		lookup.Add(1, 10);
		lookup.Add(2, 20);
		lookup.Add(3, 30);
		lookup.Add(1, 11);
		lookup.Add(3, 31);

		// Each key is grouped once with its own values
		Assert.That(Describe(lookup), Is.EqualTo(new[] { "1:10,11", "2:20", "3:30,31" }));
		Assert.That(lookup.Count, Is.EqualTo(3));
		Assert.That(lookup.GetValuesCount(3), Is.EqualTo(2));
	}

	/// <summary>Removes every value of one key and leaves the keys that share its bucket.</summary>
	[Test]
	public void RemoveAllLeavesTheOtherKeysOfTheBucket() {
		// Every key shares one bucket, and the key to remove holds the first, middle and last entries
		var lookup = new CompactLookup<int, long>(keyComparer: new SameHashComparer());
		lookup.Add(1, 10);
		lookup.Add(2, 20);
		lookup.Add(1, 11);
		lookup.Add(3, 30);
		lookup.Add(1, 12);

		// The key's values go, and the other keys keep theirs
		Assert.That(lookup.RemoveAll(1), Is.EqualTo(3));
		Assert.That(lookup.RemoveAll(1), Is.Zero);
		Assert.That(Describe(lookup), Is.EqualTo(new[] { "2:20", "3:30" }));
		Assert.That(lookup.Count, Is.EqualTo(2));
		Assert.That(lookup.ValueCount, Is.EqualTo(2));
	}

	/// <summary>Holds the pairs a LINQ lookup groups through random additions and removals, which grow the arrays and reuse freed entries.</summary>
	[Test]
	public void MatchesTheExpectedPairsThroughRandomChanges([Values(31337, 4242, 7)] int seed) {
		// Few keys make a key hold several values, and few values make values repeat
		var random = new Random(seed);
		var lookup = new CompactLookup<int, long>();
		var expected = new List<(int Key, long Value)>();
		for (var step = 1; step <= 5000; step++) {
			var key = random.Next(200);
			var value = (long)random.Next(5);
			var action = random.Next(10);
			if (action < 6) {
				lookup.Add(key, value);
				expected.Add((key, value));
			} else if (action < 9) {
				var index = expected.IndexOf((key, value));
				Assert.That(lookup.Remove(key, value), Is.EqualTo(index >= 0));
				if (index >= 0)
					expected.RemoveAt(index);
			} else
				Assert.That(lookup.RemoveAll(key), Is.EqualTo(expected.RemoveAll(pair => pair.Key == key)));

			// Every key holds the expected values, and the counts agree
			if (step % 1000 == 0) {
				Assert.That(Describe(lookup), Is.EqualTo(Describe(expected.ToLookup(pair => pair.Key, pair => pair.Value))));
				Assert.That(lookup.ValueCount, Is.EqualTo(expected.Count));
				Assert.That(lookup.Count, Is.EqualTo(expected.Select(pair => pair.Key).Distinct().Count()));
			}
		}
	}

	/// <summary>Grows the arrays to the next power of two and keeps every value, dropping the entries freed before.</summary>
	[Test]
	public void EnsureCapacityKeepsEveryValue() {
		// Fill the arrays and free two entries
		var lookup = new CompactLookup<int, long>(4);
		for (var i = 0; i < 4; i++)
			lookup.Add(i % 2, i);
		lookup.Remove(0, 0);
		lookup.Remove(1, 3);

		// The arrays grow, the remaining values stay, and a smaller capacity changes nothing
		lookup.EnsureCapacity(9);
		Assert.That(lookup.Capacity, Is.EqualTo(16));
		Assert.That(Describe(lookup), Is.EqualTo(new[] { "0:2", "1:1" }));
		lookup.EnsureCapacity(3);
		Assert.That(lookup.Capacity, Is.EqualTo(16));
		Assert.That(lookup.ValueCount, Is.EqualTo(2));
	}

	/// <summary>Fails the enumeration of a key's values, and of the groups, once the lookup changes under it.</summary>
	[Test]
	public void EnumerationFailsOnceTheLookupChanges() {
		// Two keys hold three values
		var lookup = new CompactLookup<int, long>();
		lookup.Add(1, 10);
		lookup.Add(1, 11);
		lookup.Add(2, 20);

		// A change made after the first value, or the first group, fails the next step
		Assert.That(() => {
			foreach (var _ in lookup[1])
				lookup.Add(3, 30);
		}, Throws.InvalidOperationException);
		Assert.That(() => {
			foreach (var _ in lookup)
				lookup.Remove(3, 30);
		}, Throws.InvalidOperationException);
	}

	/// <summary>
	/// Fails the enumeration of a key's values, and of the groups, when the lookup is cleared after the last value or group, instead of ending as if nothing changed.
	/// </summary>
	[Test]
	public void EnumerationFailsOnceTheLookupChangesAfterTheLastItem() {
		// One key holds one value, so the first value and the first group are the last ones
		var lookup = new CompactLookup<int, long>();
		lookup.Add(1, 10);

		// Clearing the lookup after the last item fails the step that would end the enumeration
		Assert.That(() => {
			foreach (var _ in lookup[1])
				lookup.Clear();
		}, Throws.InvalidOperationException);
		lookup.Add(1, 10);
		Assert.That(() => {
			foreach (var _ in lookup)
				lookup.Clear();
		}, Throws.InvalidOperationException);
	}

	/// <summary>
	/// Fails the enumeration of a key's values, and of the groups, when an add, a remove or a removal of a key is made from the last value or group,
	/// instead of ending as if nothing changed.
	/// </summary>
	[Test]
	public void EnumerationFailsOnceTheLookupChangesFromTheLastItem([Values] LastItemChange change, [Values] bool groups) {
		// Two keys hold three values, and the change is made once the enumeration stands on its last value or group
		var lookup = new CompactLookup<int, long>();
		lookup.Add(1, 10);
		lookup.Add(1, 11);
		lookup.Add(2, 20);
		var last = groups ? lookup.Count : lookup.GetValuesCount(1);
		Assert.That(() => {
			var read = 0;
			foreach (var item in groups ? lookup.Cast<object>() : lookup[1].Cast<object>()) {
				if (++read < last)
					continue;
				var key = groups ? ((IGrouping<int, long>)item).Key : 1;
				switch (change) {
					case LastItemChange.AddToItsKey:
						lookup.Add(key, 99);
						break;
					case LastItemChange.AddToAnotherKey:
						lookup.Add(3, 30);
						break;
					case LastItemChange.RemoveAValue:
						lookup.Remove(key, groups ? lookup[key].First() : (long)item);
						break;
					case LastItemChange.RemoveItsKey:
						lookup.RemoveAll(key);
						break;
				}
			}
		}, Throws.InvalidOperationException);
	}

	public enum LastItemChange {
		AddToItsKey,
		AddToAnotherKey,
		RemoveAValue,
		RemoveItsKey
	}

	/// <summary>Empties the lookup and keeps its arrays for the values added next.</summary>
	[Test]
	public void ClearKeepsTheArrays() {
		// Add enough values to grow the arrays, then clear them
		var lookup = new CompactLookup<int, long>();
		for (var i = 0; i < 10; i++)
			lookup.Add(i, i);
		var capacity = lookup.Capacity;
		lookup.Clear();

		// Nothing is left but the arrays, which take the next value
		Assert.That(lookup.Count, Is.Zero);
		Assert.That(lookup.ValueCount, Is.Zero);
		Assert.That(lookup, Is.Empty);
		Assert.That(lookup.Capacity, Is.EqualTo(capacity));
		lookup.Add(5, 50);
		Assert.That(Describe(lookup), Is.EqualTo(new[] { "5:50" }));
	}

	// Describes each group as its key and sorted values, in key order, so lookups compare whatever order they enumerate in
	private static string[] Describe(ILookup<int, long> lookup)
		=> lookup.OrderBy(group => group.Key).Select(group => $"{group.Key}:{string.Join(",", group.Order())}").ToArray();

	#region Inner Types

	/// <summary>Gives every key the same hash, so every key shares one bucket.</summary>
	private sealed class SameHashComparer : IEqualityComparer<int> {

		/// <summary>Compares the keys themselves.</summary>
		public bool Equals(int x, int y) => x == y;

		/// <summary>Gives every key the hash zero.</summary>
		public int GetHashCode(int obj) => 0;
	}

	#endregion

}
