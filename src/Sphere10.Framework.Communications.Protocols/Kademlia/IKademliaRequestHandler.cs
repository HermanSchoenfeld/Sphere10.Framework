// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// Answers the four requests of the Kademlia protocol for one endpoint, which is the behaviour that <see cref="KademliaProtocol.Build"/> composes
/// into a <see cref="Protocol"/>.
/// </summary>
/// <remarks>
/// A method runs on a thread-pool thread for one received request, and the requests of different peers overlap. The orchestrator is that of the
/// channel the request arrived on, which tells where it came from. A response echoes its request's <see cref="KademliaMessage.RandomID"/>, and a
/// method that throws leaves its request unanswered.
/// </remarks>
public interface IKademliaRequestHandler {
	/// <summary>Answers a PING, which asks whether the endpoint is online.</summary>
	KademliaPingResponse Ping(ProtocolOrchestrator orchestrator, KademliaPingRequest request);

	/// <summary>Answers a STORE, which asks the endpoint to hold a key-value pair.</summary>
	KademliaStoreResponse Store(ProtocolOrchestrator orchestrator, KademliaStoreRequest request);

	/// <summary>Answers a FIND_NODE, which asks for the contacts closest to a target.</summary>
	KademliaFindNodeResponse FindNode(ProtocolOrchestrator orchestrator, KademliaFindNodeRequest request);

	/// <summary>Answers a FIND_VALUE, which asks for the value of a key, or else for the contacts closest to it.</summary>
	KademliaFindValueResponse FindValue(ProtocolOrchestrator orchestrator, KademliaFindValueRequest request);
}
