// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Holds key-value pairs in memory, so they last as long as the node.</summary>
/// <remarks>
/// The storage keeps its usage in total and for every source as it changes, so reading it costs no scan. Its lock allows recursion, so a member
/// called under the storage's own write scope joins that scope.
/// </remarks>
public sealed class KademliaMemoryStorage : SynchronizedObject, IKademliaStorage {
	private readonly Dictionary<KademliaID, KademliaStoredValue> _values;
	private readonly Dictionary<IPAddress, KademliaStorageUsage> _sources;
	private long _bytes;

	/// <summary>Creates an empty storage.</summary>
	public KademliaMemoryStorage() {
		// The pairs and their usage change together under the write scope
		_values = new Dictionary<KademliaID, KademliaStoredValue>();
		_sources = new Dictionary<IPAddress, KademliaStorageUsage>();
	}

	/// <inheritdoc />
	public int Count {
		get {
			// The dictionary is read under the lock that its writers take
			using (EnterReadScope())
				return _values.Count;
		}
	}

	/// <inheritdoc />
	public KademliaStorageUsage Usage {
		get {
			// The count and the bytes are read together
			using (EnterReadScope())
				return new KademliaStorageUsage(_values.Count, _bytes);
		}
	}

	/// <inheritdoc />
	public KademliaStorageUsage GetUsage(IPAddress source) {
		// A source with no pairs has no entry
		Guard.ArgumentNotNull(source, nameof(source));
		using (EnterReadScope())
			return _sources.GetValueOrDefault(source, KademliaStorageUsage.None);
	}

	/// <inheritdoc />
	public bool TryGet(KademliaID key, out KademliaStoredValue value) {
		// The pair is returned as it is held
		using (EnterReadScope())
			return _values.TryGetValue(key, out value);
	}

	/// <inheritdoc />
	public void Set(KademliaStoredValue value) {
		// A pair replaces any pair under its key, whose usage it takes over
		Guard.ArgumentNotNull(value, nameof(value));
		using (EnterWriteScope()) {
			if (_values.TryGetValue(value.Key, out var held))
				Account(held, -1);
			_values[value.Key] = value;
			Account(value, 1);
		}
	}

	/// <inheritdoc />
	public bool Remove(KademliaID key) {
		// The pair's usage leaves with it
		using (EnterWriteScope()) {
			if (!_values.Remove(key, out var held))
				return false;
			Account(held, -1);
			return true;
		}
	}

	/// <inheritdoc />
	public KademliaStoredValue[] GetAll() {
		// The pairs are copied under the read scope, so no change is seen half done
		using (EnterReadScope())
			return _values.Values.ToArray();
	}

	// Adds a held pair to the usage, or for a sign of -1 takes it away, under the caller's write scope
	private void Account(KademliaStoredValue value, int sign) {
		// The total always changes, and a pair without a source counts against no source
		var bytes = sign * (long)(value.Value?.Length ?? 0);
		_bytes += bytes;
		if (value.Source is null)
			return;
		var usage = _sources.GetValueOrDefault(value.Source, KademliaStorageUsage.None);
		usage = new KademliaStorageUsage(usage.Pairs + sign, usage.Bytes + bytes);
		if (usage.Pairs == 0)
			_sources.Remove(value.Source);
		else
			_sources[value.Source] = usage;
	}
}
