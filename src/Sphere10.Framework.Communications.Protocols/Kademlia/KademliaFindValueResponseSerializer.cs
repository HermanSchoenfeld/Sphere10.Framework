// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaFindValueResponse"/> as the header, the value or its absence, and the contacts.</summary>
public sealed class KademliaFindValueResponseSerializer : KademliaMessageSerializerBase<KademliaFindValueResponse> {
	/// <summary>The length-prefixed value and the contacts.</summary>
	protected override long CalculateBodySize(SerializationContext context, KademliaFindValueResponse item)
		=> CalculateValueSize(item.Value) + CalculateContactsSize(context, item.Contacts);

	/// <summary>Writes the value, then the contacts.</summary>
	protected override void SerializeBody(KademliaFindValueResponse item, EndianBinaryWriter writer, SerializationContext context) {
		// A missing value is written as its absence
		WriteValue(item.Value, writer);
		WriteContacts(item.Contacts, writer, context);
	}

	/// <summary>Reads the value, then the contacts.</summary>
	protected override KademliaFindValueResponse DeserializeBody(KademliaID senderID, KademliaID randomID, EndianBinaryReader reader, SerializationContext context)
		=> new() { SenderID = senderID, RandomID = randomID, Value = ReadValue(reader), Contacts = ReadContacts(reader, context) };
}
