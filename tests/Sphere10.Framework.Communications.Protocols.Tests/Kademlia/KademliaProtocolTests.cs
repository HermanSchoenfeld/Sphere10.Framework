// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Net;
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
			new KademliaPingResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random() },
			new KademliaStoreRequest {
				SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Key = KademliaID.Random(), Value = [1, 2, 3],
				Lifetime = TimeSpan.FromHours(1), IsCached = true
			},
			new KademliaStoreResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Stored = true },
			new KademliaFindNodeRequest { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Target = KademliaID.Random() },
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

	/// <summary>A contact whose endpoint names no single node is refused.</summary>
	[TestCase("0.0.0.0", 7000)]
	[TestCase("::", 7000)]
	[TestCase("255.255.255.255", 7000)]
	[TestCase("224.0.0.1", 7000)]
	[TestCase("ff02::1", 7000)]
	[TestCase("127.0.0.1", 0)]
	public void UnreachableContactsAreRefused(string address, int port) {
		// The serializer writes any endpoint but reads back only one that names a single node
		var bytes = KademliaContactSerializer.Instance.SerializeBytesLE(new KademliaContact(KademliaID.Random(), new IPEndPoint(IPAddress.Parse(address), port)));
		Assert.That(() => KademliaContactSerializer.Instance.DeserializeBytesLE(bytes), Throws.InstanceOf<InvalidDataException>());
	}

	/// <summary>Lengths a message cannot hold are refused before anything is allocated.</summary>
	[Test]
	public void LengthsBeyondTheMessageAreRefused() {
		// A value claiming two gigabytes
		var valueSerializer = new KademliaFindValueResponseSerializer();
		var valueBytes = valueSerializer.SerializeBytesLE(
			new KademliaFindValueResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random(), Value = [1, 2, 3] });
		EndianBitConverter.Little.WriteTo(int.MaxValue, valueBytes, 2 * KademliaID.ByteLength);
		Assert.That(() => valueSerializer.DeserializeBytesLE(valueBytes), Throws.InstanceOf<InvalidDataException>());

		// A contact count the remaining bytes cannot hold
		var contactSerializer = new KademliaFindNodeResponseSerializer();
		var contactBytes = contactSerializer.SerializeBytesLE(new KademliaFindNodeResponse { SenderID = KademliaID.Random(), RandomID = KademliaID.Random() });
		EndianBitConverter.Little.WriteTo(ushort.MaxValue, contactBytes, 2 * KademliaID.ByteLength);
		Assert.That(() => contactSerializer.DeserializeBytesLE(contactBytes), Throws.InstanceOf<InvalidDataException>());

		// An address that is neither IPv4 nor IPv6
		var endpointBytes = IPEndPointSerializer.Instance.SerializeBytesLE(new IPEndPoint(IPAddress.Loopback, 80));
		endpointBytes[0] = 7;
		Assert.That(() => IPEndPointSerializer.Instance.DeserializeBytesLE(endpointBytes), Throws.InstanceOf<InvalidDataException>());
	}
}
