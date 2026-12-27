// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// The Kademlia wire protocol as a Framework <see cref="Protocol"/>: the messages of PING, STORE, FIND_NODE and FIND_VALUE under their type codes, and
/// the four requests an endpoint answers.
/// </summary>
/// <remarks>
/// <para>Every endpoint builds the same wire contract and supplies its own answers as an <see cref="IKademliaRequestHandler"/>. A
/// <see cref="KademliaNode"/> is such a handler, and anything else that speaks the protocol, such as a crawler or a test peer, builds it with a handler
/// of its own and runs it with a <see cref="ProtocolOrchestrator"/> for each channel.</para>
/// <para>The protocol has no handshake and one mode. Its requests have no response handlers, so the sender of a request takes the response from
/// <see cref="ProtocolOrchestrator.SendRequestAsync{TResponse}(object, System.Func{TResponse, bool}, System.Threading.CancellationToken)"/>, where it
/// accepts only the response that echoes the request's <see cref="KademliaMessage.RandomID"/>.</para>
/// <para>Every message starts with <see cref="Version"/>, and an endpoint refuses a message of another version while reading it, so nodes of two
/// versions fail each other's messages for a reason their logs name. The network a message belongs to follows the version, which the endpoint's
/// handler compares with its own.</para>
/// </remarks>
public static class KademliaProtocol {
	/// <summary>The version of the message layout, which is the first byte of every message. It changes whenever the layout does.</summary>
	public const byte Version = 1;

	/// <summary>The type code of the first Kademlia message in the protocol's serializer factory. The eight messages take consecutive codes from it.</summary>
	public const long MessageTypeCodeStart = SerializerFactory.UserTypeCodeStart + 0x4B00;

	/// <summary>Builds the protocol of one endpoint, whose received requests <paramref name="handler"/> answers.</summary>
	/// <returns>A protocol whose serializer factory holds the Kademlia messages and nothing else, so a peer cannot make the endpoint build another type.</returns>
	public static Protocol Build(IKademliaRequestHandler handler) {
		// The factory starts without the Framework's default serializers and takes only the object envelope
		Guard.ArgumentNotNull(handler, nameof(handler));
		var messageFactory = new SerializerFactory();
		messageFactory.Register<object, PureObjectSerializer>();

		// Each request names its response type, which its sender awaits
		return new ProtocolBuilder(messageFactory)
			.AddSerializers(factory => factory
				.Register(new KademliaPingRequestSerializer(), MessageTypeCodeStart)
				.Register(new KademliaPingResponseSerializer(), MessageTypeCodeStart + 1)
				.Register(new KademliaStoreRequestSerializer(), MessageTypeCodeStart + 2)
				.Register(new KademliaStoreResponseSerializer(), MessageTypeCodeStart + 3)
				.Register(new KademliaFindNodeRequestSerializer(), MessageTypeCodeStart + 4)
				.Register(new KademliaFindNodeResponseSerializer(), MessageTypeCodeStart + 5)
				.Register(new KademliaFindValueRequestSerializer(), MessageTypeCodeStart + 6)
				.Register(new KademliaFindValueResponseSerializer(), MessageTypeCodeStart + 7))
			.OnRequest<KademliaPingRequest, KademliaPingResponse>(handler.Ping)
			.OnRequest<KademliaStoreRequest, KademliaStoreResponse>(handler.Store)
			.OnRequest<KademliaFindNodeRequest, KademliaFindNodeResponse>(handler.FindNode)
			.OnRequest<KademliaFindValueRequest, KademliaFindValueResponse>(handler.FindValue)
			.Build();
	}
}
