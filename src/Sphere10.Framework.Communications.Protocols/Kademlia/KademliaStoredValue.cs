// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>A key-value pair a Kademlia node holds, with the time it was last stored or republished and the time it expires, both in UTC.</summary>
/// <param name="Key">The key, which is the identifier the pair is stored under.</param>
/// <param name="Value">The value's bytes.</param>
/// <param name="StoredOn">When the pair was last stored at this node or republished by it.</param>
/// <param name="ExpiresOn">When the pair stops being served and is removed.</param>
/// <param name="Source">The IP address of the node that stored the pair here, which the node's limits per source count against, or null for a pair this
/// node published or the application set.</param>
public sealed record KademliaStoredValue(KademliaID Key, byte[] Value, DateTime StoredOn, DateTime ExpiresOn, IPAddress Source = null);
