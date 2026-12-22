// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaFindValueRequest"/> as the header and the key.</summary>
public sealed class KademliaFindValueRequestSerializer : KademliaMessageSerializerBase<KademliaFindValueRequest> {
	/// <summary>The key's 20 bytes.</summary>
	protected override long CalculateBodySize(SerializationContext context, KademliaFindValueRequest item) => KademliaID.ByteLength;

	/// <summary>Writes the key.</summary>
	protected override void SerializeBody(KademliaFindValueRequest item, EndianBinaryWriter writer, SerializationContext context)
		=> KademliaIDSerializer.Instance.Serialize(item.Key, writer, context);

	/// <summary>Reads the key.</summary>
	protected override KademliaFindValueRequest DeserializeBody(KademliaID senderID, KademliaID randomID, EndianBinaryReader reader, SerializationContext context)
		=> new() { SenderID = senderID, RandomID = randomID, Key = KademliaIDSerializer.Instance.Deserialize(reader, context) };
}
