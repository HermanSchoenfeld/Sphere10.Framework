// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>A snapshot of one bucket of a <see cref="KademliaRoutingTable"/>, which covers every identifier that starts with its prefix.</summary>
/// <param name="Prefix">An identifier whose first <paramref name="Depth"/> bits are the bucket's prefix and whose other bits are zero.</param>
/// <param name="Depth">The length of the prefix, which is the bucket's depth in the routing tree.</param>
/// <param name="Contacts">The contacts, the least recently seen first.</param>
/// <param name="Replacements">The contacts waiting to replace a stale contact, the most recently seen first.</param>
/// <param name="LastLookup">When a lookup last targeted an identifier in the bucket's range, in UTC.</param>
public sealed record KademliaBucket(KademliaID Prefix, int Depth, KademliaContact[] Contacts, KademliaContact[] Replacements, DateTime LastLookup) {
	/// <summary>Whether <paramref name="id"/> is in the bucket's range.</summary>
	public bool Covers(KademliaID id) => id.SharedPrefixLength(Prefix) >= Depth;
}
