// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Answers a <see cref="KademliaFindNodeRequest"/>.</summary>
public sealed record KademliaFindNodeResponse : KademliaMessage {
	/// <summary>Up to k contacts closest to the target, without the node that asked.</summary>
	public KademliaContact[] Contacts { get; init; } = [];
}
