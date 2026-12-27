// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


namespace Sphere10.Framework.Communications.Protocols;

/// <summary>How much a storage holds: a number of pairs and the length of their values together.</summary>
/// <param name="Pairs">The pairs.</param>
/// <param name="Bytes">The length of their values together.</param>
public sealed record KademliaStorageUsage(int Pairs, long Bytes) {
	/// <summary>No pairs.</summary>
	public static KademliaStorageUsage None { get; } = new(0, 0);
}
