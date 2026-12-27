// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>Tests the Kademlia wire format and the serializer factory a node's protocol uses.</summary>
[TestFixture]
public class KademliaProtocolTests {

	/// <summary>Every message reads back through the envelope serializer and factory an orchestrator uses.</summary>
	[Test]
	public async Task MessagesRoundTripThroughTheProtocol() {
		// An IPv4 and an IPv6 contact, and one message of each kind
		await using var node = new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0));
		var serializer = new ProtocolMessageEnvelopeSerializer(node.Protocol.Factory.GetSerializer<object>());
		var contacts = new[] {
			new KademliaContact(KademliaID.Random(), new IPEndPoint(IPAddress.Loopback, 1234)),
			new KademliaContact(KademliaID.Random(), new IPEndPoint(IPAddress.IPv6Loopback, 4321))
		};
		var messages = new KademliaMessage[] {
			new KademliaPingRequest { SenderID = KademliaID.Random(), RandomID = KademliaID.Random() },
			new KademliaPingResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Token = [9, 8, 7] },
			new KademliaStoreRequest {
				SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Key = KademliaID.Random(), Value = [1, 2, 3],
				Lifetime = TimeSpan.FromHours(1), IsCached = true
			},
			new KademliaStoreResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Stored = true },
			new KademliaStoreResponse {
				SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Token = new byte[KademliaMessage.MaxTokenLength], Withheld = true
			},
			new KademliaFindNodeRequest { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Target = KademliaID.Random(), Token = [1] },
			new KademliaFindNodeResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Contacts = contacts },
			new KademliaFindValueRequest { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Key = KademliaID.Random() },
			new KademliaFindValueResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Value = [4, 5] },
			new KademliaFindValueResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Contacts = contacts }
		};

		// Each copy has the type and the values of its original
		foreach (var message in messages) {
			var envelope = new ProtocolMessageEnvelope { DispatchType = ProtocolDispatchType.Request, RequestID = 1, Message = message };
			var copy = serializer.DeserializeBytesLE(serializer.SerializeBytesLE(envelope)).Message;
			Assert.That(copy, Is.TypeOf(message.GetType()));
			Assert.That(copy, Is.EqualTo(message).UsingPropertiesComparer());
		}
	}

	/// <summary>Each message has the bytes the wire format gives it, written out here by hand, so nodes of different releases understand each other.</summary>
	[Test]
	public void MessagesHaveTheirWireBytes() {
		// The version, the network with its low byte first, two identifiers, a three-byte token and the withheld flag begin every message
		const uint NetworkID = 0xA4A3A2A1;
		var senderID = new KademliaID(Enumerable.Range(0x01, KademliaID.ByteLength).Select(x => (byte)x).ToArray());
		var randomID = new KademliaID(Enumerable.Range(0x21, KademliaID.ByteLength).Select(x => (byte)x).ToArray());
		var key = new KademliaID(Enumerable.Range(0x41, KademliaID.ByteLength).Select(x => (byte)x).ToArray());
		byte[] token = [9, 8, 7];
		byte[] header = [1, 0xA1, 0xA2, 0xA3, 0xA4, .. senderID.ToByteArray(), .. randomID.ToByteArray(), 3, 9, 8, 7, 0];
		byte[] withheldHeader = [1, 0xA1, 0xA2, 0xA3, 0xA4, .. senderID.ToByteArray(), .. randomID.ToByteArray(), 3, 9, 8, 7, 1];

		// A contact is its identifier, the length of its address, the address and the port, whose low byte comes first
		var contact4 = new KademliaContact(new KademliaID(Enumerable.Range(0x61, KademliaID.ByteLength).Select(x => (byte)x).ToArray()),
			new IPEndPoint(IPAddress.Loopback, 1234));
		var contact6 = new KademliaContact(new KademliaID(Enumerable.Range(0x81, KademliaID.ByteLength).Select(x => (byte)x).ToArray()),
			new IPEndPoint(IPAddress.IPv6Loopback, 4321));
		byte[] contact4Bytes = [.. contact4.ID.ToByteArray(), 4, 127, 0, 0, 1, 0xD2, 0x04];
		byte[] contact6Bytes = [.. contact6.ID.ToByteArray(), 16, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0xE1, 0x10];

		// PING and its answer are the header alone
		Assert.That(new KademliaPingRequestSerializer().SerializeBytesLE(
			new KademliaPingRequest { NetworkID = NetworkID, SenderID = senderID, RandomID = randomID, Token = token }), Is.EqualTo(header));
		Assert.That(new KademliaPingResponseSerializer().SerializeBytesLE(
			new KademliaPingResponse { NetworkID = NetworkID, SenderID = senderID, RandomID = randomID, Token = token, Withheld = true }),
			Is.EqualTo(withheldHeader));

		// STORE adds the key, the value behind its four-byte length, the lifetime in seconds as four bytes and the cached flag, and its answer one flag
		Assert.That(new KademliaStoreRequestSerializer().SerializeBytesLE(new KademliaStoreRequest {
			NetworkID = NetworkID, SenderID = senderID, RandomID = randomID, Token = token, Key = key, Value = [1, 2, 3], Lifetime = TimeSpan.FromHours(1),
			IsCached = true
		}), Is.EqualTo((byte[])[.. header, .. key.ToByteArray(), 3, 0, 0, 0, 1, 2, 3, 0x10, 0x0E, 0, 0, 1]));
		Assert.That(new KademliaStoreResponseSerializer().SerializeBytesLE(
			new KademliaStoreResponse { NetworkID = NetworkID, SenderID = senderID, RandomID = randomID, Token = token, Stored = true }),
			Is.EqualTo((byte[])[.. header, 1]));
		Assert.That(new KademliaStoreResponseSerializer().SerializeBytesLE(
			new KademliaStoreResponse { NetworkID = NetworkID, SenderID = senderID, RandomID = randomID, Token = token, Withheld = true }),
			Is.EqualTo((byte[])[.. withheldHeader, 0]));

		// FIND_NODE adds the target, and its answer the contacts behind their two-byte count
		Assert.That(new KademliaFindNodeRequestSerializer().SerializeBytesLE(
			new KademliaFindNodeRequest { NetworkID = NetworkID, SenderID = senderID, RandomID = randomID, Token = token, Target = key }),
			Is.EqualTo((byte[])[.. header, .. key.ToByteArray()]));
		Assert.That(new KademliaFindNodeResponseSerializer().SerializeBytesLE(
			new KademliaFindNodeResponse { NetworkID = NetworkID, SenderID = senderID, RandomID = randomID, Token = token, Contacts = [contact4, contact6] }),
			Is.EqualTo((byte[])[.. header, 2, 0, .. contact4Bytes, .. contact6Bytes]));

		// FIND_VALUE adds the key. Its answer starts with a flag that says whether a value follows behind its four-byte length, and ends with the contacts.
		Assert.That(new KademliaFindValueRequestSerializer().SerializeBytesLE(
			new KademliaFindValueRequest { NetworkID = NetworkID, SenderID = senderID, RandomID = randomID, Token = token, Key = key }),
			Is.EqualTo((byte[])[.. header, .. key.ToByteArray()]));
		Assert.That(new KademliaFindValueResponseSerializer().SerializeBytesLE(
			new KademliaFindValueResponse { NetworkID = NetworkID, SenderID = senderID, RandomID = randomID, Token = token, Value = [4, 5] }),
			Is.EqualTo((byte[])[.. header, 1, 2, 0, 0, 0, 4, 5, 0, 0]));
		Assert.That(new KademliaFindValueResponseSerializer().SerializeBytesLE(
			new KademliaFindValueResponse { NetworkID = NetworkID, SenderID = senderID, RandomID = randomID, Token = token, Contacts = [contact4] }),
			Is.EqualTo((byte[])[.. header, 0, 1, 0, .. contact4Bytes]));
	}

	/// <summary>A message of another version is refused at its first byte, whatever follows it.</summary>
	[Test]
	public void MessageOfAnotherVersionIsRefused() {
		// A PING of this version reads back, and the same bytes under another version do not
		var serializer = new KademliaPingRequestSerializer();
		var bytes = serializer.SerializeBytesLE(new KademliaPingRequest { SenderID = KademliaID.Random(), RandomID = KademliaID.Random() });
		Assert.That(bytes[0], Is.EqualTo(KademliaProtocol.Version));
		Assert.That(serializer.DeserializeBytesLE(bytes), Is.Not.Null);
		foreach (var version in new byte[] { 0, 2, 255 }) {
			bytes[0] = version;
			Assert.That(() => serializer.DeserializeBytesLE(bytes), Throws.InstanceOf<InvalidDataException>());
		}

	}

	/// <summary>A message travels in an envelope behind its type code, which starts at the protocol's first code and follows the order of the messages.</summary>
	[Test]
	public async Task MessagesTravelUnderTheirTypeCodes() {
		// A PING without a token is 47 bytes long, and the envelope and the type code come before it
		await using var node = new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0));
		var serializer = new ProtocolMessageEnvelopeSerializer(node.Protocol.Factory.GetSerializer<object>());
		var senderID = new KademliaID(Enumerable.Range(0x01, KademliaID.ByteLength).Select(x => (byte)x).ToArray());
		var randomID = new KademliaID(Enumerable.Range(0x21, KademliaID.ByteLength).Select(x => (byte)x).ToArray());
		var messages = new KademliaMessage[] {
			new KademliaPingRequest { SenderID = senderID, RandomID = randomID },
			new KademliaPingResponse { SenderID = senderID, RandomID = randomID },
			new KademliaStoreRequest { SenderID = senderID, RandomID = randomID },
			new KademliaStoreResponse { SenderID = senderID, RandomID = randomID },
			new KademliaFindNodeRequest { SenderID = senderID, RandomID = randomID },
			new KademliaFindNodeResponse { SenderID = senderID, RandomID = randomID },
			new KademliaFindValueRequest { SenderID = senderID, RandomID = randomID },
			new KademliaFindValueResponse { SenderID = senderID, RandomID = randomID }
		};

		// An envelope is its four-byte marker, the dispatch type of a request, the request ID and the payload's length. The payload begins with a byte that
		// says an object follows and its type code, 0x14B00 for the first message, as a variable-length integer of three bytes whose last counts up. The
		// message then starts with its version and the four bytes of its network, which is 0 here.
		var prefixes = messages.Select(message => {
			var bytes = serializer.SerializeBytesLE(new ProtocolMessageEnvelope { DispatchType = ProtocolDispatchType.Request, RequestID = 7, Message = message });
			return bytes.AsSpan(0, bytes.AsSpan().IndexOf(senderID.ToByteArray())).ToArray();
		}).ToArray();
		var payloadLengths = new byte[] { 51, 51, 80, 52, 71, 53, 71, 54 };
		for (var index = 0; index < messages.Length; index++)
			Assert.That(prefixes[index], Is.EqualTo(new byte[] {
				0, 1, 2, 3, 1, 7, 0, 0, 0, payloadLengths[index], 0, 0, 0, 1, 0x84, 0x95, (byte)index, KademliaProtocol.Version, 0, 0, 0, 0
			}));
	}

	/// <summary>A node's protocol factory holds the Kademlia messages and nothing a peer could use to name other types.</summary>
	[Test]
	public async Task ProtocolFactoryHoldsOnlyTheKademliaMessages() {
		// The factory knows object and the eight messages
		await using var node = new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0));
		Assert.That(node.Protocol.Factory.RegisteredTypes, Is.EquivalentTo(new[] {
			typeof(object),
			typeof(KademliaPingRequest),
			typeof(KademliaPingResponse),
			typeof(KademliaStoreRequest),
			typeof(KademliaStoreResponse),
			typeof(KademliaFindNodeRequest),
			typeof(KademliaFindNodeResponse),
			typeof(KademliaFindValueRequest),
			typeof(KademliaFindValueResponse)
		}));
	}

	/// <summary>The protocol is built with a request handler for each of the four requests and no response handler, and validates.</summary>
	[Test]
	public void ProtocolDeclaresTheFourRequests() {
		// Each request handler names the response type its sender awaits
		var protocol = KademliaProtocol.Build(new KademliaPingOnlyHandler(KademliaID.Random()));
		var mode = protocol.Modes[0];
		Assert.That(protocol.Validate().IsSuccess, Is.True);
		Assert.That(protocol.Handshake.Type, Is.EqualTo(ProtocolHandshakeType.None));
		Assert.That(mode.RequestHandlers.ToDictionary(x => x.Key, x => x.Value.ResponseType), Is.EquivalentTo(new Dictionary<Type, Type> {
			[typeof(KademliaPingRequest)] = typeof(KademliaPingResponse),
			[typeof(KademliaStoreRequest)] = typeof(KademliaStoreResponse),
			[typeof(KademliaFindNodeRequest)] = typeof(KademliaFindNodeResponse),
			[typeof(KademliaFindValueRequest)] = typeof(KademliaFindValueResponse)
		}));
		Assert.That(mode.ResponseHandlers.Keys, Is.Empty);
		Assert.That(mode.CommandHandlers.Keys, Is.Empty);
		Assert.That(() => KademliaProtocol.Build(null), Throws.ArgumentNullException);
	}

	/// <summary>An endpoint that is no node answers a node with the protocol it builds for its own handler.</summary>
	[Test]
	public async Task ProtocolServesAnEndpointThatIsNoNode() {
		// The endpoint runs the protocol on each channel of its own server, as a node does
		var handler = new KademliaPingOnlyHandler(KademliaID.Random());
		var protocol = KademliaProtocol.Build(handler);
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
		var orchestrators = new SynchronizedList<Task>();
		server.ChannelCreated += channel => orchestrators.Add(new ProtocolOrchestrator(channel, protocol).StartAsync(CancellationToken.None));
		var serving = server.RunAsync();

		// A node that pings the endpoint learns the handler's identifier and takes it for a contact
		await using var node = new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0));
		node.Start();
		var contact = await node.PingAsync(server.LocalEndpoint);
		Assert.That(contact, Is.EqualTo(new KademliaContact(handler.ID, server.LocalEndpoint)));
		Assert.That(handler.Pings, Is.EqualTo(1));
		Assert.That(node.RoutingTable.GetClosestContacts(handler.ID, 1), Is.EqualTo(new[] { contact }));

		// A request the handler leaves unanswered fails its sender when the request timeout ends, so the lookup finds no node that answers
		Assert.That(await node.FindNodeAsync(KademliaID.Random()), Is.Empty);
		server.Stop();
		await serving;
		await Task.WhenAll(orchestrators.ToArray());
	}

	/// <summary>A contact whose endpoint names no single node is refused.</summary>
	[TestCase("0.0.0.0", 7000)]
	[TestCase("::", 7000)]
	[TestCase("255.255.255.255", 7000)]
	[TestCase("224.0.0.1", 7000)]
	[TestCase("ff02::1", 7000)]
	[TestCase("127.0.0.1", 0)]
	public void UnreachableContactsAreRefused(string address, int port) {
		// The serializer writes any endpoint but reads back only one that names a single node
		var serializer = new KademliaContactSerializer();
		var bytes = serializer.SerializeBytesLE(new KademliaContact(KademliaID.Random(), new IPEndPoint(IPAddress.Parse(address), port)));
		Assert.That(() => serializer.DeserializeBytesLE(bytes), Throws.InstanceOf<InvalidDataException>());
	}

	/// <summary>Lengths a message cannot hold are refused before anything is allocated.</summary>
	[Test]
	public void LengthsBeyondTheMessageAreRefused() {
		// A found value claiming two gigabytes, behind its flag and a header of the version, the network, two identifiers, an empty token and the
		// withheld flag
		const int tokenLengthOffset = 1 + sizeof(uint) + 2 * KademliaID.ByteLength;
		const int headerSize = tokenLengthOffset + 2;
		var valueSerializer = new KademliaFindValueResponseSerializer();
		var valueBytes = valueSerializer.SerializeBytesLE(
			new KademliaFindValueResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Value = [1, 2, 3] });
		Assert.That(valueSerializer.DeserializeBytesLE(valueBytes).Value, Is.EqualTo(new byte[] { 1, 2, 3 }));
		EndianBitConverter.Little.WriteTo(int.MaxValue, valueBytes, headerSize + 1);
		Assert.That(() => valueSerializer.DeserializeBytesLE(valueBytes), Throws.InstanceOf<InvalidDataException>());

		// A stored value claiming one byte more than the message holds behind its key
		var storeSerializer = new KademliaStoreRequestSerializer();
		var storeBytes = storeSerializer.SerializeBytesLE(
			new KademliaStoreRequest { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Key = KademliaID.Random(), Value = [1, 2, 3] });
		Assert.That(storeSerializer.DeserializeBytesLE(storeBytes).Value, Is.EqualTo(new byte[] { 1, 2, 3 }));
		EndianBitConverter.Little.WriteTo(storeBytes.Length - headerSize - KademliaID.ByteLength - sizeof(uint) + 1, storeBytes, headerSize + KademliaID.ByteLength);
		Assert.That(() => storeSerializer.DeserializeBytesLE(storeBytes), Throws.InstanceOf<InvalidDataException>());

		// A contact count the remaining bytes cannot hold
		var contactSerializer = new KademliaFindNodeResponseSerializer();
		var contactBytes = contactSerializer.SerializeBytesLE(new KademliaFindNodeResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random() });
		EndianBitConverter.Little.WriteTo(ushort.MaxValue, contactBytes, headerSize);
		Assert.That(() => contactSerializer.DeserializeBytesLE(contactBytes), Throws.InstanceOf<InvalidDataException>());

		// A token longer than a message carries, which is refused when written and when read
		var pingSerializer = new KademliaPingRequestSerializer();
		var tooLong = new KademliaPingRequest { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Token = new byte[KademliaMessage.MaxTokenLength + 1] };
		Assert.That(() => pingSerializer.SerializeBytesLE(tooLong), Throws.InstanceOf<ArgumentException>());
		var pingBytes = pingSerializer.SerializeBytesLE(new KademliaPingRequest { SenderID = KademliaID.Random(), RandomID = KademliaID.Random() });
		pingBytes[tokenLengthOffset] = KademliaMessage.MaxTokenLength + 1;
		Assert.That(() => pingSerializer.DeserializeBytesLE(pingBytes), Throws.InstanceOf<InvalidDataException>());

		// An address that is neither IPv4 nor IPv6
		var endpointBytes = IPEndPointSerializer.Instance.SerializeBytesLE(new IPEndPoint(IPAddress.Loopback, 80));
		endpointBytes[0] = 7;
		Assert.That(() => IPEndPointSerializer.Instance.DeserializeBytesLE(endpointBytes), Throws.InstanceOf<InvalidDataException>());
	}
}
