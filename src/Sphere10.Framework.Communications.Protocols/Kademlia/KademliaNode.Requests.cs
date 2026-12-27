// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;

namespace Sphere10.Framework.Communications.Protocols;

// The node's answers to its peers' requests, with the admission that every request passes, the tokens that prove a requester's endpoint and the
// four handlers of the protocol.
public sealed partial class KademliaNode {
	// The bytes of the keyed hash that make a token, and of the secret key it is made with
	private const int TokenLength = 16;
	private const int TokenKeyLength = 32;

	private readonly byte[] _tokenKey;

	// Tokens change every half token lifetime, and a token of the current or the previous period is accepted
	private long TokenPeriod => Now.Ticks / (Settings.TokenLifetime.Ticks / 2);

	/// <summary>Answers a PING by naming this node, whatever the request's endpoint proved, as the answer is no larger than the ping and its token.</summary>
	KademliaPingResponse IKademliaRequestHandler.Ping(ProtocolOrchestrator orchestrator, KademliaPingRequest request)
		=> Answer(request, AcceptRequest(orchestrator, request), new KademliaPingResponse());

	/// <summary>
	/// Answers a STORE, which needs a token this node gave its endpoint. A pair within the value limit that the validator accepts is then held as a
	/// cached copy or a replica, for at most the value lifetime, if it fits within the limits of its storage and of the address it came from.
	/// </summary>
	KademliaStoreResponse IKademliaRequestHandler.Store(ProtocolOrchestrator orchestrator, KademliaStoreRequest request) {
		// A request without a valid token gets the token alone
		var admitted = AcceptRequest(orchestrator, request);
		if (!admitted.TokenValid)
			return Answer(request, admitted, new KademliaStoreResponse { Withheld = true });

		// A pair beyond the value limit or without a lifetime is declined, as is one the validator refuses, which is asked outside the storage's lock
		if (request.Value.Length > Settings.MaxValueLength || request.Lifetime <= TimeSpan.Zero)
			return Answer(request, admitted, new KademliaStoreResponse());
		if (AskValidator(x => x.ValidateStore(admitted.Sender, request.Key, request.Value, request.IsCached)) is { IsFailure: true } verdict) {
			_logger.Debug($"A STORE of {request.Key} from {admitted.Sender} was refused: {verdict.ErrorMessages.ToDelimittedString("; ")}");
			return Answer(request, admitted, new KademliaStoreResponse());
		}

		// A copy of the same value keeps its source and the later expiry, while a new pair or another value must fit within the limits of the storage
		// and of the address it came from. One write scope makes reading the usage and writing the pair one step, so the limits hold among the
		// STOREs that arrive at once.
		var storage = request.IsCached ? CacheStorage : ReplicaStorage;
		var source = admitted.Sender.Endpoint.Address;
		var now = Now;
		var expiresOn = now + (request.Lifetime < Settings.ValueLifetime ? request.Lifetime : Settings.ValueLifetime);
		KademliaStoredValue stored = null;
		var isChange = false;
		using (storage.EnterWriteScope()) {
			var isHeld = storage.TryGet(request.Key, out var held);
			if (isHeld && held.Value.AsSpan().SequenceEqual(request.Value)) {
				stored = held with { StoredOn = now, ExpiresOn = held.ExpiresOn > expiresOn ? held.ExpiresOn : expiresOn };
			} else {
				var usage = storage.Usage;
				var sourceUsage = storage.GetUsage(source);
				var heldLength = isHeld ? held.Value.Length : 0;
				var heldFromSource = isHeld && Equals(held.Source, source);
				isChange = usage.Pairs + (isHeld ? 0 : 1) <= Settings.MaxStoredPairs
					&& usage.Bytes - heldLength + request.Value.Length <= Settings.MaxStoredBytes
					&& sourceUsage.Pairs + (heldFromSource ? 0 : 1) <= Settings.MaxStoredPairsPerSource
					&& sourceUsage.Bytes - (heldFromSource ? heldLength : 0) + request.Value.Length <= Settings.MaxStoredBytesPerSource;
				if (isChange)
					stored = new KademliaStoredValue(request.Key, request.Value, now, expiresOn, source);
			}
			if (stored is not null)
				storage.Set(stored);
		}

		// Subscribers hear of a new pair or another value once the storage's scope has closed
		if (isChange)
			NotifyValueStored(storage, stored);
		return Answer(request, admitted, new KademliaStoreResponse { Stored = stored is not null });
	}

	/// <summary>
	/// Answers a FIND_NODE from a requester that proved its endpoint with the k closest contacts whose last request did not fail, without the
	/// requester itself, and any other with the token alone.
	/// </summary>
	KademliaFindNodeResponse IKademliaRequestHandler.FindNode(ProtocolOrchestrator orchestrator, KademliaFindNodeRequest request) {
		// A withheld answer names no contact
		var admitted = AcceptRequest(orchestrator, request);
		return Answer(request, admitted, new KademliaFindNodeResponse {
			Withheld = !admitted.Proven,
			Contacts = admitted.Proven ? RoutingTable.GetClosestAnsweringContacts(request.Target, Settings.BucketCapacity, admitted.Sender.ID) : []
		});
	}

	/// <summary>
	/// Answers a FIND_VALUE from a requester that proved its endpoint with the value this node holds, or else with the k closest contacts as for a
	/// FIND_NODE, and any other with the token alone.
	/// </summary>
	KademliaFindValueResponse IKademliaRequestHandler.FindValue(ProtocolOrchestrator orchestrator, KademliaFindValueRequest request) {
		// A held value is the whole answer
		var admitted = AcceptRequest(orchestrator, request);
		if (!admitted.Proven)
			return Answer(request, admitted, new KademliaFindValueResponse { Withheld = true });
		var value = GetHeldValue(request.Key);
		return Answer(request, admitted, value is not null
			? new KademliaFindValueResponse { Value = value }
			: new KademliaFindValueResponse { Contacts = RoutingTable.GetClosestAnsweringContacts(request.Key, Settings.BucketCapacity, admitted.Sender.ID) });
	}

	// Admits a request. One of another network, or one that claims this node's ID, is refused and so stays unanswered. Otherwise its sender is
	// recorded as having sent a request, its channel stays open, and the result tells whether the request proved its endpoint, with the token to
	// answer with
	private AdmittedRequest AcceptRequest(ProtocolOrchestrator orchestrator, KademliaMessage request) {
		// The sender is reached at the endpoint its datagram came from
		var channel = (UDPServer.UDPServerChannel)orchestrator.Channel;
		var sender = new KademliaContact(request.SenderID, channel.Endpoint);
		if (request.NetworkID != Settings.NetworkID)
			throw new ProtocolException($"A request from {sender.Endpoint} belongs to network {request.NetworkID}, and this node to network {Settings.NetworkID}");
		if (sender.ID == ID)
			throw new ProtocolException($"A request from {sender.Endpoint} claimed this node's ID");

		// A valid token proves the endpoint for as long as the channel lasts, and a proven endpoint keeps its channel open for the idle timeout
		var period = TokenPeriod;
		var token = request.Token ?? [];
		var tokenValid = Tools.Crypto.FixedTimeEquals(token, GetToken(channel.Endpoint, period))
			|| Tools.Crypto.FixedTimeEquals(token, GetToken(channel.Endpoint, period - 1));
		var proven = tokenValid;
		if (_peers.TryGetValue(channel, out var peer))
			proven = peer.Admit(tokenValid, Now, Settings.RequestTimeout, Settings.ChannelIdleTimeout);
		ContactSeen(sender, false);
		return new AdmittedRequest(sender, GetToken(channel.Endpoint, period), proven, tokenValid);
	}

	// Completes a response with the header that every answer carries, which is this node's network and identifier, the request's random identifier
	// and the token for the requester's endpoint
	private TResponse Answer<TResponse>(KademliaMessage request, AdmittedRequest admitted, TResponse response)
		where TResponse : KademliaMessage
		=> response with { NetworkID = Settings.NetworkID, SenderID = ID, RandomID = request.RandomID, Token = admitted.Token };

	// The token of an endpoint for a token period, a keyed hash of the period and the endpoint under this node's secret key, so only this node makes it
	private byte[] GetToken(IPEndPoint endpoint, long period) {
		// The period, the address and the port are hashed together, and the hash's first bytes make the token
		byte[] subject = [
			.. EndianBitConverter.Little.GetBytes(period), .. endpoint.Address.GetAddressBytes(), .. EndianBitConverter.Little.GetBytes((ushort)endpoint.Port)
		];
		return Tools.Crypto.HMAC(CHF.SHA2_256, _tokenKey, subject).AsSpan(0, TokenLength).ToArray();
	}

	#region Inner Types

	/// <summary>An admitted request's sender, the token to answer it with, and what it proved.</summary>
	/// <param name="Sender">The node that sent the request, at the endpoint its datagram came from.</param>
	/// <param name="Token">The token for the sender's endpoint, which every response carries.</param>
	/// <param name="Proven">Whether the request proved its endpoint, by its token or by the peer's answers to this node.</param>
	/// <param name="TokenValid">Whether the request carried a valid token, which a STORE needs.</param>
	private sealed record AdmittedRequest(KademliaContact Sender, byte[] Token, bool Proven, bool TokenValid);

	#endregion
}
