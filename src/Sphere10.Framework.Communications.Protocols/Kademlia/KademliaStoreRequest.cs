// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Asks a node to hold a key-value pair, which is the paper's STORE.</summary>
public sealed record KademliaStoreRequest : KademliaMessage {
	/// <summary>The key the pair is stored under.</summary>
	public KademliaID Key { get; init; }

	/// <summary>The value's bytes.</summary>
	public byte[] Value { get; init; } = [];

	/// <summary>How long the recipient holds the pair, in whole seconds on the wire.</summary>
	/// <remarks>A published pair carries what remains of its lifetime. A cached pair carries a lifetime that halves for every node a lookup found
	/// between the recipient and the key.</remarks>
	public TimeSpan Lifetime { get; init; }

	/// <summary>Whether the pair is a copy that a lookup leaves on its way, which the recipient serves but does not republish.</summary>
	public bool IsCached { get; init; }
}
