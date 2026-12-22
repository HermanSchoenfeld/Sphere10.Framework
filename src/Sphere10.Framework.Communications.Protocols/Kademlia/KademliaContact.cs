// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Net;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>A Kademlia node's identifier and the UDP endpoint that reaches it.</summary>
/// <param name="ID">The node's identifier.</param>
/// <param name="Endpoint">The endpoint the node receives datagrams on.</param>
public sealed record KademliaContact(KademliaID ID, IPEndPoint Endpoint) {
	/// <summary>The identifier and endpoint, for logs.</summary>
	public override string ToString() => $"{ID} at {Endpoint}";
}
