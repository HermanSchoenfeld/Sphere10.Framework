// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Holds key-value pairs in memory, so they last as long as the node.</summary>
public sealed class KademliaMemoryStorage : IKademliaStorage {
	private readonly SynchronizedDictionary<KademliaID, KademliaStoredValue> _values;

	/// <summary>Creates an empty storage.</summary>
	public KademliaMemoryStorage() => _values = new SynchronizedDictionary<KademliaID, KademliaStoredValue>();

	/// <inheritdoc />
	public int Count => _values.Count;

	/// <inheritdoc />
	public bool TryGet(KademliaID key, out KademliaStoredValue value) => _values.TryGetValue(key, out value);

	/// <inheritdoc />
	public void Set(KademliaStoredValue value) {
		// A pair replaces any pair under its key
		Guard.ArgumentNotNull(value, nameof(value));
		_values[value.Key] = value;
	}

	/// <inheritdoc />
	public bool Replace(KademliaStoredValue expected, KademliaStoredValue replacement) {
		// The pair is replaced only while the expected pair, or no pair, is held under its key
		Guard.ArgumentNotNull(replacement, nameof(replacement));
		Guard.Argument(expected is null || expected.Key == replacement.Key, nameof(replacement), "A pair can only replace a pair under the same key");
		using (_values.EnterWriteScope()) {
			var exists = _values.TryGetValue(replacement.Key, out var held);
			if (expected is null ? exists : !exists || !Equals(held, expected))
				return false;
			_values[replacement.Key] = replacement;
			return true;
		}
	}

	/// <inheritdoc />
	public bool Remove(KademliaStoredValue value) {
		// The pair is removed only while no newer pair has replaced it
		Guard.ArgumentNotNull(value, nameof(value));
		using (_values.EnterWriteScope())
			return _values.TryGetValue(value.Key, out var held) && Equals(held, value) && _values.Remove(value.Key);
	}

	/// <inheritdoc />
	public KademliaStoredValue[] GetAll() {
		// The pairs are copied under the read scope, so no change is seen half done
		using (_values.EnterReadScope())
			return _values.Values.ToArray();
	}
}
