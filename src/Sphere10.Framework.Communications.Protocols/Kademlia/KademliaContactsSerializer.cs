// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes the contacts a Kademlia message names as their count in two bytes followed by each contact.</summary>
/// <remarks>
/// Contacts come from untrusted peers, so a count is checked against the bytes the message has left before the array is allocated. The reader's stream
/// must therefore end where the message ends.
/// </remarks>
public sealed class KademliaContactsSerializer : ItemSerializerBase<KademliaContact[]> {
	private readonly KademliaContactSerializer _contactSerializer;

	/// <summary>Creates the serializer of each contact.</summary>
	public KademliaContactsSerializer() {
		// Every contact is written and read alike
		_contactSerializer = new KademliaContactSerializer();
	}

	/// <summary>The two bytes of the count and the size of every contact.</summary>
	public override long CalculateSize(SerializationContext context, KademliaContact[] item) {
		// An IPv6 contact is longer than an IPv4 one, so each is sized for itself
		var size = PrimitiveSerializer<ushort>.Instance.ConstantSize;
		foreach (var contact in item)
			size += _contactSerializer.CalculateSize(context, contact);
		return size;
	}

	/// <summary>Writes the count, then each contact.</summary>
	public override void Serialize(KademliaContact[] item, EndianBinaryWriter writer, SerializationContext context) {
		// A message names at most 65535 contacts
		PrimitiveSerializer<ushort>.Instance.Serialize(checked((ushort)item.Length), writer, context);
		foreach (var contact in item)
			_contactSerializer.Serialize(contact, writer, context);
	}

	/// <summary>Reads the contacts, and throws an <see cref="InvalidDataException"/> for a count that the bytes the message has left cannot hold.</summary>
	public override KademliaContact[] Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// The count is checked against the smallest contact before the array is allocated
		var count = PrimitiveSerializer<ushort>.Instance.Deserialize(reader, context);
		if (count > (reader.BaseStream.Length - reader.BaseStream.Position) / KademliaContactSerializer.MinimumSize)
			throw new InvalidDataException($"{count} contacts do not fit in the message");
		var contacts = new KademliaContact[count];
		for (var index = 0; index < count; index++)
			contacts[index] = _contactSerializer.Deserialize(reader, context);
		return contacts;
	}
}
