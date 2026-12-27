// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>An endpoint's answers to the Kademlia protocol that names itself to a PING and leaves every other request unanswered.</summary>
internal sealed class KademliaPingOnlyHandler : IKademliaRequestHandler {
	private readonly Synchronized<int> _pings = new(0);

	/// <summary>Creates the answers of the endpoint with the identifier <paramref name="id"/>.</summary>
	public KademliaPingOnlyHandler(KademliaID id) {
		// The endpoint keeps no contacts and no pairs
		ID = id;
	}

	/// <summary>The identifier the endpoint answers as.</summary>
	public KademliaID ID { get; }

	/// <summary>The pings the endpoint has answered.</summary>
	public int Pings => _pings.Value;

	/// <summary>Names the endpoint and counts the ping.</summary>
	public KademliaPingResponse Ping(ProtocolOrchestrator orchestrator, KademliaPingRequest request) {
		// The read and the write form one step
		using (_pings.EnterWriteScope())
			_pings.Value++;
		return new KademliaPingResponse { SenderID = ID, RandomID = request.RandomID };
	}

	/// <summary>Leaves the request unanswered.</summary>
	public KademliaStoreResponse Store(ProtocolOrchestrator orchestrator, KademliaStoreRequest request)
		=> throw new NotSupportedException("The endpoint stores nothing");

	/// <summary>Leaves the request unanswered.</summary>
	public KademliaFindNodeResponse FindNode(ProtocolOrchestrator orchestrator, KademliaFindNodeRequest request)
		=> throw new NotSupportedException("The endpoint names no contacts");

	/// <summary>Leaves the request unanswered.</summary>
	public KademliaFindValueResponse FindValue(ProtocolOrchestrator orchestrator, KademliaFindValueRequest request)
		=> throw new NotSupportedException("The endpoint holds no values");
}
