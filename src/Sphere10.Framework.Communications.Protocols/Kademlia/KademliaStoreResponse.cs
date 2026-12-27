// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Answers a <see cref="KademliaStoreRequest"/>.</summary>
public sealed record KademliaStoreResponse : KademliaMessage {
	/// <summary>Whether the recipient holds the pair, which it declines when the value exceeds its <see cref="KademliaSettings.MaxValueLength"/>.</summary>
	public bool Stored { get; init; }
}
