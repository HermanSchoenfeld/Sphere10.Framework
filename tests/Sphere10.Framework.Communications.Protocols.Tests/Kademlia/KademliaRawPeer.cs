// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// A UDP socket that speaks a node's wire protocol without being a node, so a test can send requests a node would not send, answer late or not at
/// all, and see every datagram the socket receives.
/// </summary>
/// <remarks>A test uses one peer from one thread at a time.</remarks>
internal sealed class KademliaRawPeer : IDisposable {
	private readonly UdpClient _socket;
	private readonly ProtocolMessageEnvelopeSerializer _serializer;
	private readonly Queue<Datagram> _passedOver;
	private int _lastRequestID;

	/// <summary>
	/// Binds a socket on <paramref name="address"/>, or on the loopback address when it is null, that reads and writes the messages of
	/// <paramref name="protocol"/>.
	/// </summary>
	public KademliaRawPeer(Protocol protocol, IPAddress address = null) {
		// The node's factory knows every Kademlia message
		_socket = new UdpClient(new IPEndPoint(address ?? IPAddress.Loopback, 0));
		_serializer = new ProtocolMessageEnvelopeSerializer(protocol.Factory.GetSerializer<object>());
		_passedOver = new Queue<Datagram>();
	}

	/// <summary>The identifier the peer names as the sender of its messages.</summary>
	public KademliaID ID { get; init; } = KademliaID.Random();

	/// <summary>The endpoint the socket is bound to.</summary>
	public IPEndPoint LocalEndpoint => (IPEndPoint)_socket.Client.LocalEndPoint;

	/// <summary>The peer as a contact.</summary>
	public KademliaContact Contact => new(ID, LocalEndpoint);

	/// <summary>Sends <paramref name="message"/> to <paramref name="endpoint"/> in one envelope.</summary>
	/// <returns>The datagram's length.</returns>
	public async Task<int> SendAsync(IPEndPoint endpoint, ProtocolDispatchType dispatchType, int requestID, object message) {
		// One envelope makes one datagram
		var datagram = _serializer.SerializeBytesLE(new ProtocolMessageEnvelope { DispatchType = dispatchType, RequestID = requestID, Message = message });
		await _socket.SendAsync(datagram, endpoint);
		return datagram.Length;
	}

	/// <summary>
	/// Sends <paramref name="request"/> to <paramref name="endpoint"/> and waits within <paramref name="timeout"/> for the response with its request ID.
	/// Other datagrams that arrive meanwhile wait for <see cref="ReceiveAsync"/>.
	/// </summary>
	/// <returns>The response, and the lengths of the request's and the response's datagrams.</returns>
	public async Task<(TResponse Response, int RequestLength, int ResponseLength)> RequestAsync<TResponse>(IPEndPoint endpoint, KademliaMessage request, TimeSpan timeout)
		where TResponse : KademliaMessage {
		// Each request gets its own request ID, which the response echoes
		var requestID = ++_lastRequestID;
		var requestLength = await SendAsync(endpoint, ProtocolDispatchType.Request, requestID, request);
		using var cancellation = new CancellationTokenSource(timeout);
		while (true) {
			// A datagram that answers another exchange is kept for ReceiveAsync
			var datagram = await ReceiveDatagramAsync(cancellation.Token);
			if (datagram.Envelope.DispatchType == ProtocolDispatchType.Response && datagram.Envelope.RequestID == requestID)
				return ((TResponse)datagram.Envelope.Message, requestLength, datagram.Length);
			_passedOver.Enqueue(datagram);
		}
	}

	/// <summary>Receives the next datagram, a request passed over first, or null when none arrives within <paramref name="timeout"/>.</summary>
	public async Task<Datagram> ReceiveAsync(TimeSpan timeout) {
		// A datagram that a request passed over came first
		if (_passedOver.TryDequeue(out var passedOver))
			return passedOver;
		using var cancellation = new CancellationTokenSource(timeout);
		try {
			return await ReceiveDatagramAsync(cancellation.Token);
		} catch (OperationCanceledException) {
			return null;
		}
	}

	/// <summary>
	/// Stores a pair at the node at <paramref name="endpoint"/> for an hour as a node would, with the token that a ping of it gets first.
	/// </summary>
	/// <returns>Whether the node stored the pair.</returns>
	public async Task<bool> StoreAsync(IPEndPoint endpoint, KademliaID key, byte[] value, bool isCached, TimeSpan timeout, uint networkID = 0) {
		// The ping's answer carries the token that proves this peer's endpoint
		var (pong, _, _) = await RequestAsync<KademliaPingResponse>(endpoint,
			new KademliaPingRequest { NetworkID = networkID, SenderID = ID, RandomID = KademliaID.Random() }, timeout);
		var store = new KademliaStoreRequest {
			NetworkID = networkID, SenderID = ID, RandomID = KademliaID.Random(), Token = pong.Token, Key = key, Value = value,
			Lifetime = TimeSpan.FromHours(1), IsCached = isCached
		};
		return (await RequestAsync<KademliaStoreResponse>(endpoint, store, timeout)).Response.Stored;
	}

	/// <summary>Answers the request that <paramref name="request"/> carried with <paramref name="response"/>.</summary>
	public Task<int> AnswerAsync(Datagram request, KademliaMessage response)
		=> SendAsync(request.Sender, ProtocolDispatchType.Response, request.Envelope.RequestID, response);

	/// <summary>Closes the socket.</summary>
	public void Dispose() => _socket.Dispose();

	// Reads one datagram from the socket as an envelope
	private async Task<Datagram> ReceiveDatagramAsync(CancellationToken cancellationToken) {
		// Every datagram a node sends holds one envelope
		var result = await _socket.ReceiveAsync(cancellationToken);
		return new Datagram(_serializer.DeserializeBytesLE(result.Buffer), result.RemoteEndPoint, result.Buffer.Length);
	}

	/// <summary>A datagram the peer received.</summary>
	/// <param name="Envelope">The envelope it held.</param>
	/// <param name="Sender">The endpoint it came from.</param>
	/// <param name="Length">Its length in bytes.</param>
	public sealed record Datagram(ProtocolMessageEnvelope Envelope, IPEndPoint Sender, int Length) {
		/// <summary>The message the envelope held, as a Kademlia message.</summary>
		public KademliaMessage Message => Envelope.Message as KademliaMessage;
	}
}
