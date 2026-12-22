// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using System.Linq;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaMessage"/> as the sender's identifier and the random identifier, followed by the fields of its type.</summary>
/// <remarks>Messages come from untrusted peers, so every length is checked against the bytes the message has left before anything is allocated.</remarks>
public abstract class KademliaMessageSerializerBase<TMessage> : ItemSerializerBase<TMessage> where TMessage : KademliaMessage {
	/// <summary>The bytes of the two identifiers that start every message.</summary>
	protected const int HeaderSize = 2 * KademliaID.ByteLength;

	/// <summary>The header's size and the size of the message's own fields.</summary>
	public override long CalculateSize(SerializationContext context, TMessage item) => HeaderSize + CalculateBodySize(context, item);

	/// <summary>Writes the header, then the message's own fields.</summary>
	public override void Serialize(TMessage item, EndianBinaryWriter writer, SerializationContext context) {
		// The header names the sender and the exchange
		KademliaIDSerializer.Instance.Serialize(item.SenderID, writer, context);
		KademliaIDSerializer.Instance.Serialize(item.RandomID, writer, context);
		SerializeBody(item, writer, context);
	}

	/// <summary>Reads the header, then the message's own fields.</summary>
	public override TMessage Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// The header's identifiers complete the message the fields create
		var senderID = KademliaIDSerializer.Instance.Deserialize(reader, context);
		var randomID = KademliaIDSerializer.Instance.Deserialize(reader, context);
		return DeserializeBody(senderID, randomID, reader, context);
	}

	/// <summary>The size of the message's own fields.</summary>
	protected abstract long CalculateBodySize(SerializationContext context, TMessage item);

	/// <summary>Writes the message's own fields.</summary>
	protected abstract void SerializeBody(TMessage item, EndianBinaryWriter writer, SerializationContext context);

	/// <summary>Reads the message's own fields and creates the message with the header's identifiers.</summary>
	protected abstract TMessage DeserializeBody(KademliaID senderID, KademliaID randomID, EndianBinaryReader reader, SerializationContext context);

	/// <summary>The size of a value that <see cref="WriteValue"/> writes.</summary>
	protected static long CalculateValueSize(byte[] value) => sizeof(int) + (value?.Length ?? 0);

	/// <summary>Writes a value as its length, or -1 for no value, followed by its bytes.</summary>
	protected static void WriteValue(byte[] value, EndianBinaryWriter writer) {
		// A null value is a length of -1 without bytes
		writer.Write(value?.Length ?? -1);
		if (value is not null)
			writer.Write(value);
	}

	/// <summary>Reads a value that <see cref="WriteValue"/> wrote, refusing a length that exceeds the bytes the message has left.</summary>
	protected static byte[] ReadValue(EndianBinaryReader reader) {
		// The length is checked before the value is allocated
		var length = reader.ReadInt32();
		if (length == -1)
			return null;
		if (length < 0 || length > reader.BaseStream.Length - reader.BaseStream.Position)
			throw new InvalidDataException($"A value of {length} bytes does not fit in the message");
		return reader.ReadBytesOrThrow(length);
	}

	/// <summary>The size of contacts that <see cref="WriteContacts"/> writes.</summary>
	protected static long CalculateContactsSize(SerializationContext context, KademliaContact[] contacts)
		=> sizeof(ushort) + contacts.Sum(x => KademliaContactSerializer.Instance.CalculateSize(context, x));

	/// <summary>Writes contacts as their count followed by each contact.</summary>
	protected static void WriteContacts(KademliaContact[] contacts, EndianBinaryWriter writer, SerializationContext context) {
		// A message carries at most 65535 contacts
		writer.Write(checked((ushort)contacts.Length));
		foreach (var contact in contacts)
			KademliaContactSerializer.Instance.Serialize(contact, writer, context);
	}

	/// <summary>Reads contacts that <see cref="WriteContacts"/> wrote, refusing a count that the bytes the message has left cannot hold.</summary>
	protected static KademliaContact[] ReadContacts(EndianBinaryReader reader, SerializationContext context) {
		// The count is checked against the smallest contact before the array is allocated
		var count = reader.ReadUInt16();
		if (count > (reader.BaseStream.Length - reader.BaseStream.Position) / KademliaContactSerializer.MinimumSize)
			throw new InvalidDataException($"{count} contacts do not fit in the message");
		var contacts = new KademliaContact[count];
		for (var index = 0; index < count; index++)
			contacts[index] = KademliaContactSerializer.Instance.Deserialize(reader, context);
		return contacts;
	}
}
