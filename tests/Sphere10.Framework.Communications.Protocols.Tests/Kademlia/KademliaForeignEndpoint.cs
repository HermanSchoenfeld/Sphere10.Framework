// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// An endpoint that answers every Kademlia request at once as a node of another network than the request's. A node counts such an answer as a failed
/// request, as it counts a request that timed out, so a test puts this endpoint where a node stopped and the node's peers learn of the stop from a
/// datagram instead of from a timer.
/// </summary>
/// <remarks>
/// The endpoint sends no request of its own and keeps no contacts and no pairs. No node admits it as a contact, because a node admits only the
/// senders of its own network.
/// </remarks>
internal sealed class KademliaForeignEndpoint : IKademliaRequestHandler, IAsyncDisposable {
	private readonly UDPServer _server;
	private readonly Protocol _protocol;
	private readonly KademliaID _id;

	/// <summary>Creates the endpoint that will listen on <paramref name="localEndpoint"/>.</summary>
	public KademliaForeignEndpoint(IPEndPoint localEndpoint) {
		// Every channel gets an orchestrator that answers with this endpoint's four handlers
		_id = KademliaID.Random();
		_protocol = KademliaProtocol.Build(this);
		_server = new UDPServer(localEndpoint);
		_server.ChannelCreated += channel => _ = new ProtocolOrchestrator(channel, _protocol).StartAsync(CancellationToken.None);
	}

	/// <summary>Binds the endpoint's socket, after which it answers.</summary>
	public void Start() => _ = _server.RunAsync();

	/// <summary>Answers for another network.</summary>
	public KademliaPingResponse Ping(ProtocolOrchestrator orchestrator, KademliaPingRequest request) => Answer(request, new KademliaPingResponse());

	/// <summary>Answers for another network, having stored nothing.</summary>
	public KademliaStoreResponse Store(ProtocolOrchestrator orchestrator, KademliaStoreRequest request) => Answer(request, new KademliaStoreResponse());

	/// <summary>Answers for another network, naming no contact.</summary>
	public KademliaFindNodeResponse FindNode(ProtocolOrchestrator orchestrator, KademliaFindNodeRequest request)
		=> Answer(request, new KademliaFindNodeResponse());

	/// <summary>Answers for another network, with neither a value nor a contact.</summary>
	public KademliaFindValueResponse FindValue(ProtocolOrchestrator orchestrator, KademliaFindValueRequest request)
		=> Answer(request, new KademliaFindValueResponse());

	/// <summary>Stops the endpoint and releases its socket.</summary>
	public ValueTask DisposeAsync() => _server.DisposeAsync();

	// Completes a response with the request's random identifier, which makes the requester take it as the answer, and with a network that is not
	// the request's, which makes the requester refuse it
	private TResponse Answer<TResponse>(KademliaMessage request, TResponse response)
		where TResponse : KademliaMessage
		=> response with { NetworkID = unchecked(request.NetworkID + 1), SenderID = _id, RandomID = request.RandomID };
}
