// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>A Kademlia request or response, which names the node that sent it and the exchange it belongs to.</summary>
public abstract class KademliaMessage {
	/// <summary>The identifier of the node that sent the message, which the recipient records as seen.</summary>
	public KademliaID SenderID { get; init; }

	/// <summary>A random identifier that a request carries and its response echoes, so a response that answers another request is refused.</summary>
	public KademliaID RandomID { get; init; }
}
