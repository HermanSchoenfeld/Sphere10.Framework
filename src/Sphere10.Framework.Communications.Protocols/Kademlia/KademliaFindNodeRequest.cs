// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Asks a node for the contacts it knows closest to a target, which is the paper's FIND_NODE.</summary>
public sealed record KademliaFindNodeRequest : KademliaMessage {
	/// <summary>The identifier the contacts should be close to.</summary>
	public KademliaID Target { get; init; }
}
