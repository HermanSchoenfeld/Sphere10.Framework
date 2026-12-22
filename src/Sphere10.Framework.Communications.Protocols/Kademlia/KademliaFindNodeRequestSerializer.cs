// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaFindNodeRequest"/> as the header and the target.</summary>
public sealed class KademliaFindNodeRequestSerializer : KademliaMessageSerializerBase<KademliaFindNodeRequest> {
	/// <summary>The target's 20 bytes.</summary>
	protected override long CalculateBodySize(SerializationContext context, KademliaFindNodeRequest item) => KademliaID.ByteLength;

	/// <summary>Writes the target.</summary>
	protected override void SerializeBody(KademliaFindNodeRequest item, EndianBinaryWriter writer, SerializationContext context)
		=> KademliaIDSerializer.Instance.Serialize(item.Target, writer, context);

	/// <summary>Reads the target.</summary>
	protected override KademliaFindNodeRequest DeserializeBody(KademliaID senderID, KademliaID randomID, EndianBinaryReader reader, SerializationContext context)
		=> new() { SenderID = senderID, RandomID = randomID, Target = KademliaIDSerializer.Instance.Deserialize(reader, context) };
}
