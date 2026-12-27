// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Asks a node for the value of a key, or else for the contacts it knows closest to the key, which is the paper's FIND_VALUE.</summary>
public sealed record KademliaFindValueRequest : KademliaMessage {
	/// <summary>The key whose value is sought.</summary>
	public KademliaID Key { get; init; }
}
