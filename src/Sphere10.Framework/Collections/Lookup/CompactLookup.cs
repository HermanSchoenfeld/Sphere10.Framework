// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Sphere10.Framework;

/// <summary>
/// A mutable <see cref="ILookup{TKey, TElement}"/> that keeps every value in one array of entries, chained by the hash of their keys, so a value costs its key,
/// itself and one link. It suits millions of small values, such as record indexes grouped by the hash of their keys, where an
/// <see cref="ExtendedLookup{TKey, TValue}"/> would give every key a collection of its own.
/// </summary>
/// <remarks>
/// A key may hold the same value more than once, and the values of a key enumerate in no set order. A removed value frees its entry for the next value added. The
/// arrays double when every entry is in use and never shrink. An enumeration fails once the lookup changes under it.
/// </remarks>
/// <typeparam name="TKey">Type of key</typeparam>
/// <typeparam name="TValue">Type of value</typeparam>
public class CompactLookup<TKey, TValue> : ILookup<TKey, TValue> {
	private const int MinimumCapacity = 4;
	private const int MaximumCapacity = 1 << 30;
	private const uint FibonacciMultiplier = 2654435769;

	private readonly IEqualityComparer<TKey> _keyComparer;
	private readonly IEqualityComparer<TValue> _valueComparer;
	private int[] _buckets;
	private Entry[] _entries;
	private int _bucketShift;
	private int _entriesUsed;
	private int _freeList;
	private int _freeCount;
	private int _version;

	/// <summary>Creates an empty lookup with room for <paramref name="capacity"/> values before its arrays grow.</summary>
	public CompactLookup(int capacity = 0, IEqualityComparer<TKey> keyComparer = null, IEqualityComparer<TValue> valueComparer = null) {
		// Both arrays have a power of two length, so the top bits of a key's mixed hash pick its bucket
		Guard.ArgumentInRange(capacity, 0, MaximumCapacity, nameof(capacity));
		_keyComparer = keyComparer ?? EqualityComparer<TKey>.Default;
		_valueComparer = valueComparer ?? EqualityComparer<TValue>.Default;
		_buckets = [];
		_entries = [];
		Resize((int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(capacity, MinimumCapacity)));
	}

	/// <summary>The number of keys holding at least one value.</summary>
	public int Count { get; private set; }

	/// <summary>The number of values of every key.</summary>
	public int ValueCount => _entriesUsed - _freeCount;

	/// <summary>The number of values the lookup holds before its arrays grow.</summary>
	public int Capacity => _entries.Length;

	/// <summary>Enumerates the values of <paramref name="key"/>, which are none when the key holds no value.</summary>
	public IEnumerable<TValue> this[TKey key] {
		get {
			// The values are read from the key's chain as the enumeration goes, and each step checks the version before it reads the next link, so a change after
			// the last value fails the enumeration too
			var version = _version;
			for (var link = _buckets[GetBucket(key)]; link > 0; link = _entries[link - 1].Next) {
				if (_keyComparer.Equals(_entries[link - 1].Key, key))
					yield return _entries[link - 1].Value;
				CheckVersion(version);
			}
		}
	}

	/// <summary>Adds <paramref name="value"/> to the values of <paramref name="key"/>.</summary>
	public void Add(TKey key, TValue value) {
		// A key that held no value adds to the key count
		var bucket = GetBucket(key);
		if (!ContainsKey(bucket, key))
			Count++;

		// A freed entry is taken before a new one, and the arrays double once every entry is in use
		int index;
		if (_freeList > 0) {
			index = _freeList - 1;
			_freeList = -1 - _entries[index].Next;
			_freeCount--;
		} else {
			if (_entriesUsed == _entries.Length) {
				Guard.Ensure(_entries.Length < MaximumCapacity, "The lookup holds as many values as it can");
				Resize(_entries.Length * 2);
				bucket = GetBucket(key);
			}
			index = _entriesUsed++;
		}

		// The entry heads its bucket's chain
		_entries[index] = new Entry { Key = key, Next = _buckets[bucket], Value = value };
		_buckets[bucket] = index + 1;
		_version++;
	}

	/// <summary>Removes one of the values of <paramref name="key"/> equal to <paramref name="value"/>.</summary>
	/// <returns>Whether the key held the value.</returns>
	public bool Remove(TKey key, TValue value) {
		// Find the first entry of the key holding the value, and the entry before it in the chain
		var bucket = GetBucket(key);
		var previous = 0;
		var link = _buckets[bucket];
		while (link > 0 && !(_keyComparer.Equals(_entries[link - 1].Key, key) && _valueComparer.Equals(_entries[link - 1].Value, value))) {
			previous = link;
			link = _entries[link - 1].Next;
		}
		if (link == 0)
			return false;

		// The entry is freed, and a key left without values leaves the key count
		Unlink(bucket, previous, link);
		if (!ContainsKey(bucket, key))
			Count--;
		return true;
	}

	/// <summary>Removes every value of <paramref name="key"/>.</summary>
	/// <returns>The number of values removed.</returns>
	public int RemoveAll(TKey key) {
		// Each entry of the key is freed, and the entry before it stays the same for the next one
		var bucket = GetBucket(key);
		var removed = 0;
		var previous = 0;
		var link = _buckets[bucket];
		while (link > 0) {
			var next = _entries[link - 1].Next;
			if (_keyComparer.Equals(_entries[link - 1].Key, key)) {
				Unlink(bucket, previous, link);
				removed++;
			} else
				previous = link;
			link = next;
		}

		// A key that held values leaves the key count
		if (removed > 0)
			Count--;
		return removed;
	}

	/// <summary>Whether <paramref name="key"/> holds at least one value.</summary>
	public bool Contains(TKey key) => ContainsKey(GetBucket(key), key);

	/// <summary>The number of values <paramref name="key"/> holds.</summary>
	public int GetValuesCount(TKey key) {
		// Count the entries of the key in its bucket's chain
		var count = 0;
		for (var link = _buckets[GetBucket(key)]; link > 0; link = _entries[link - 1].Next)
			if (_keyComparer.Equals(_entries[link - 1].Key, key))
				count++;
		return count;
	}

	/// <summary>Grows the arrays to hold at least <paramref name="capacity"/> values, such as before adding values whose number is known.</summary>
	public void EnsureCapacity(int capacity) {
		// The arrays only grow, to the next power of two
		Guard.ArgumentInRange(capacity, 0, MaximumCapacity, nameof(capacity));
		if (capacity > _entries.Length)
			Resize((int)BitOperations.RoundUpToPowerOf2((uint)capacity));
	}

	/// <summary>Removes every key and value, keeping the arrays for the values added next.</summary>
	public void Clear() {
		// Every bucket empties and every entry is released, so the next value added takes the first entry
		Array.Clear(_buckets);
		Array.Clear(_entries, 0, _entriesUsed);
		_entriesUsed = 0;
		_freeList = 0;
		_freeCount = 0;
		Count = 0;
		_version++;
	}

	/// <summary>Enumerates the keys holding values, each grouped with its values.</summary>
	public IEnumerator<IGrouping<TKey, TValue>> GetEnumerator() {
		// A chain may hold several keys, and a key is grouped at its first entry in the chain. Each step checks the version before it reads the next link or
		// bucket, so a change after the last group fails the enumeration too
		var version = _version;
		for (var bucket = 0; bucket < _buckets.Length; bucket++) {
			for (var link = _buckets[bucket]; link > 0; link = _entries[link - 1].Next) {
				var key = _entries[link - 1].Key;
				var first = _buckets[bucket];
				while (!_keyComparer.Equals(_entries[first - 1].Key, key))
					first = _entries[first - 1].Next;
				if (first == link)
					yield return new Grouping<TKey, TValue>(key, this[key]);
				CheckVersion(version);
			}
		}
	}

	/// <summary>Enumerates the keys holding values, each grouped with its values.</summary>
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	// Picks the bucket of a key from the top bits of its hash times the Fibonacci multiplier, which spreads hashes that differ only in their low or high bits
	private int GetBucket(TKey key) => (int)(((uint)_keyComparer.GetHashCode(key) * FibonacciMultiplier) >> _bucketShift);

	// Whether the chain of a key's bucket holds an entry of the key
	private bool ContainsKey(int bucket, TKey key) {
		// The chain may also hold other keys whose hashes share the bucket
		for (var link = _buckets[bucket]; link > 0; link = _entries[link - 1].Next)
			if (_keyComparer.Equals(_entries[link - 1].Key, key))
				return true;
		return false;
	}

	// Takes an entry out of its bucket's chain and onto the free list, releasing what its key and value refer to
	private void Unlink(int bucket, int previous, int link) {
		// The entry before it, or the bucket when it heads the chain, links past it
		ref var entry = ref _entries[link - 1];
		if (previous == 0)
			_buckets[bucket] = entry.Next;
		else
			_entries[previous - 1].Next = entry.Next;

		// The freed entry heads the free list
		entry = new Entry { Next = -1 - _freeList };
		_freeList = link;
		_freeCount++;
		_version++;
	}

	// Moves the entries in use, in index order, into arrays of the given power of two length, which drops the freed entries and chains the rest into new buckets
	private void Resize(int capacity) {
		// Each entry in use heads the chain of its key's new bucket
		var entries = new Entry[capacity];
		var buckets = new int[capacity];
		_bucketShift = 32 - BitOperations.Log2((uint)capacity);
		var count = 0;
		for (var index = 0; index < _entriesUsed; index++) {
			ref var entry = ref _entries[index];
			if (entry.Next < 0)
				continue;
			var bucket = GetBucket(entry.Key);
			entries[count] = new Entry { Key = entry.Key, Next = buckets[bucket], Value = entry.Value };
			buckets[bucket] = ++count;
		}

		// The lookup takes the new arrays, which have no free entries
		_entries = entries;
		_buckets = buckets;
		_entriesUsed = count;
		_freeList = 0;
		_freeCount = 0;
		_version++;
	}

	// Fails an enumeration once the lookup changed under it, as the collections of the base library do
	private void CheckVersion(int version) {
		// Every change counts up the version
		if (version != _version)
			throw new InvalidOperationException("The lookup changed during the enumeration");
	}

	#region Inner Types

	// A value with its key and the link to the next entry of its bucket's chain, or once freed, minus one less the link to the next free entry. The key and the
	// link come first, so an int key and a long value fill sixteen bytes
	private struct Entry {
		public TKey Key;
		public int Next;
		public TValue Value;
	}

	#endregion

}
