// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Net;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Holds the key-value pairs of one role of a Kademlia node, such as the pairs it published or the pairs other nodes stored at it.</summary>
/// <remarks>
/// <para>A storage is a synchronized object that several threads call at once. Each member is one step by itself. A caller that needs several
/// members to be one step takes the storage's write scope around them, or its read scope when it only reads, as a node does when it admits a STORE
/// against the storage's limits. A storage therefore lets the thread that holds one of its scopes call its members.</para>
/// <para>The node decides what has expired, so a storage keeps a pair until it is removed. A storage may return another instance of a pair than it
/// was given, as one that reads from disk does, so pairs are compared by their fields and never by reference.</para>
/// </remarks>
public interface IKademliaStorage : ISynchronizedObject {
	/// <summary>The number of pairs held.</summary>
	int Count { get; }

	/// <summary>The pairs held and the length of their values together.</summary>
	KademliaStorageUsage Usage { get; }

	/// <summary>The pairs held whose <see cref="KademliaStoredValue.Source"/> is <paramref name="source"/>, and the length of their values together.</summary>
	KademliaStorageUsage GetUsage(IPAddress source);

	/// <summary>Gets the pair held under <paramref name="key"/>.</summary>
	bool TryGet(KademliaID key, out KademliaStoredValue value);

	/// <summary>Holds <paramref name="value"/> under its key, replacing any pair held there.</summary>
	void Set(KademliaStoredValue value);

	/// <summary>Removes the pair held under <paramref name="key"/>.</summary>
	/// <returns>Whether a pair was held there.</returns>
	bool Remove(KademliaID key);

	/// <summary>A snapshot of every pair held.</summary>
	KademliaStoredValue[] GetAll();
}
