// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaFindNodeResponse"/> as the header and the contacts.</summary>
public sealed class KademliaFindNodeResponseSerializer : KademliaMessageSerializerBase<KademliaFindNodeResponse> {
	/// <summary>The count and the contacts.</summary>
	protected override long CalculateBodySize(SerializationContext context, KademliaFindNodeResponse item) => CalculateContactsSize(context, item.Contacts);

	/// <summary>Writes the contacts.</summary>
	protected override void SerializeBody(KademliaFindNodeResponse item, EndianBinaryWriter writer, SerializationContext context)
		=> WriteContacts(item.Contacts, writer, context);

	/// <summary>Reads the contacts.</summary>
	protected override KademliaFindNodeResponse DeserializeBody(KademliaID senderID, KademliaID randomID, EndianBinaryReader reader, SerializationContext context)
		=> new() { SenderID = senderID, RandomID = randomID, Contacts = ReadContacts(reader, context) };
}
