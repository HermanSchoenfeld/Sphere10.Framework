// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Answers a <see cref="KademliaFindValueRequest"/> with the value, or with contacts when the recipient does not hold the key.</summary>
public sealed record KademliaFindValueResponse : KademliaMessage {
	/// <summary>The value, or null when the recipient does not hold the key.</summary>
	public byte[] Value { get; init; }

	/// <summary>When there is no value, up to k contacts closest to the key, without the node that asked.</summary>
	public KademliaContact[] Contacts { get; init; } = [];
}
