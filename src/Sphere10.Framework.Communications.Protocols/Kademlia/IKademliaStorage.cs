// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Holds the key-value pairs of one role of a Kademlia node, such as the pairs it published or the pairs other nodes stored at it.</summary>
/// <remarks>An implementation is called from several threads at once. The node decides what has expired, so a storage keeps a pair until it is removed.</remarks>
public interface IKademliaStorage {
	/// <summary>The number of pairs held.</summary>
	int Count { get; }

	/// <summary>Gets the pair held under <paramref name="key"/>.</summary>
	bool TryGet(KademliaID key, out KademliaStoredValue value);

	/// <summary>Holds <paramref name="value"/> under its key, replacing any pair held there.</summary>
	void Set(KademliaStoredValue value);

	/// <summary>
	/// Holds <paramref name="replacement"/> in place of <paramref name="expected"/> if that is still the pair held under its key, or, for a null
	/// <paramref name="expected"/>, if no pair is held under the key of <paramref name="replacement"/>. The comparison and the write are one step.
	/// </summary>
	bool Replace(KademliaStoredValue expected, KademliaStoredValue replacement);

	/// <summary>Removes <paramref name="value"/> if it is still the pair held under its key, so a pair stored again since is kept.</summary>
	bool Remove(KademliaStoredValue value);

	/// <summary>A snapshot of every pair held.</summary>
	KademliaStoredValue[] GetAll();
}
