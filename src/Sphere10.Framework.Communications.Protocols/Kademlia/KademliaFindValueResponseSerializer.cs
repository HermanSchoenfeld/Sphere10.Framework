// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// Serializes a <see cref="KademliaFindValueResponse"/> as the header, whether it carries a value, the value as its length in four bytes and its
/// bytes when it does, and the contacts.
/// </summary>
public sealed class KademliaFindValueResponseSerializer : KademliaMessageSerializerBase<KademliaFindValueResponse> {
	private readonly ByteArraySerializer _valueSerializer;
	private readonly KademliaContactsSerializer _contactsSerializer;

	/// <summary>Creates the serializers of the value and of the contacts the response names.</summary>
	public KademliaFindValueResponseSerializer() {
		// The value's length takes four bytes, and the serializer refuses a length the message does not hold before it allocates the value
		_valueSerializer = new ByteArraySerializer(SizeDescriptorStrategy.UseUInt32);
		_contactsSerializer = new KademliaContactsSerializer();
	}

	/// <summary>The flag, the length-prefixed value when there is one, and the contacts.</summary>
	protected override long CalculateBodySize(SerializationContext context, KademliaFindValueResponse item)
		=> PrimitiveSerializer<bool>.Instance.ConstantSize + (item.Value is null ? 0 : _valueSerializer.CalculateSize(context, item.Value))
			+ _contactsSerializer.CalculateSize(context, item.Contacts);

	/// <summary>Writes whether there is a value, the value, then the contacts.</summary>
	protected override void SerializeBody(KademliaFindValueResponse item, EndianBinaryWriter writer, SerializationContext context) {
		// A response without a value writes only the flag for it
		PrimitiveSerializer<bool>.Instance.Serialize(item.Value is not null, writer, context);
		if (item.Value is not null)
			_valueSerializer.Serialize(item.Value, writer, context);
		_contactsSerializer.Serialize(item.Contacts, writer, context);
	}

	/// <summary>Reads the value when the flag announces one, then the contacts.</summary>
	protected override KademliaFindValueResponse DeserializeBody(EndianBinaryReader reader, SerializationContext context) {
		// The fields are read in the order they were written
		var value = PrimitiveSerializer<bool>.Instance.Deserialize(reader, context) ? _valueSerializer.Deserialize(reader, context) : null;
		return new KademliaFindValueResponse { Value = value, Contacts = _contactsSerializer.Deserialize(reader, context) };
	}
}
