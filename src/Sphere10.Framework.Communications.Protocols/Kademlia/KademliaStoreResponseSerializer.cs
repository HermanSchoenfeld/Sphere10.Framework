// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaStoreResponse"/> as the header and the stored flag.</summary>
public sealed class KademliaStoreResponseSerializer : KademliaMessageSerializerBase<KademliaStoreResponse> {
	/// <summary>One byte for the flag.</summary>
	protected override long CalculateBodySize(SerializationContext context, KademliaStoreResponse item) => PrimitiveSerializer<bool>.Instance.ConstantSize;

	/// <summary>Writes the flag.</summary>
	protected override void SerializeBody(KademliaStoreResponse item, EndianBinaryWriter writer, SerializationContext context)
		=> PrimitiveSerializer<bool>.Instance.Serialize(item.Stored, writer, context);

	/// <summary>Reads the flag.</summary>
	protected override KademliaStoreResponse DeserializeBody(EndianBinaryReader reader, SerializationContext context)
		=> new() { Stored = PrimitiveSerializer<bool>.Instance.Deserialize(reader, context) };
}
