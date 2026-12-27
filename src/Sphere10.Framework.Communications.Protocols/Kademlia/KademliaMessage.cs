// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// A Kademlia request or response, which names the node that sent it and the exchange it belongs to, and carries the token that proves where a request
/// came from.
/// </summary>
/// <remarks>
/// <para>A node answers a request whose endpoint it has not proven with a token alone, as <see cref="Withheld"/> says, so a request whose source address
/// was forged cannot make the node send a larger answer to that address.</para>
/// <para>A message is a record that does not change once created, so a <c>with</c> expression makes the copy that carries another token. Its token,
/// value and contacts are arrays, which record equality compares by reference.</para>
/// </remarks>
public abstract record KademliaMessage {
	/// <summary>The most bytes a <see cref="Token"/> carries.</summary>
	public const int MaxTokenLength = 32;

	/// <summary>
	/// The network the sender belongs to, which is <see cref="KademliaSettings.NetworkID"/> of its node. A node answers and accepts only the messages
	/// of its own network, so two networks that reach each other's endpoints never mix their contacts or pairs.
	/// </summary>
	public uint NetworkID { get; init; }

	/// <summary>The identifier of the node that sent the message, which the recipient records as seen.</summary>
	public KademliaID SenderID { get; init; }

	/// <summary>A random identifier that a request carries and its response echoes, so a response that answers another request is refused.</summary>
	public KademliaID RandomID { get; init; }

	/// <summary>
	/// In a response, a token for the endpoint the request came from, which the requester's later requests to this node carry to prove that they come
	/// from that endpoint. In a request, the token the recipient last gave the sender, or none.
	/// </summary>
	public byte[] Token { get; init; } = [];

	/// <summary>
	/// Whether the node that sent this response withheld its answer because the request did not prove its endpoint, so the requester asks again with
	/// <see cref="Token"/>. A request never sets it.
	/// </summary>
	public bool Withheld { get; init; }
}
