// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaStoreRequest"/> as the key, the value, the lifetime in whole seconds and the cached flag.</summary>
public sealed class KademliaStoreRequestSerializer : KademliaMessageSerializerBase<KademliaStoreRequest> {
	/// <summary>The key, the length-prefixed value, four bytes of lifetime and the flag.</summary>
	protected override long CalculateBodySize(SerializationContext context, KademliaStoreRequest item)
		=> KademliaID.ByteLength + CalculateValueSize(item.Value) + sizeof(uint) + sizeof(bool);

	/// <summary>Writes the key, the value, the lifetime and the flag.</summary>
	protected override void SerializeBody(KademliaStoreRequest item, EndianBinaryWriter writer, SerializationContext context) {
		// The lifetime travels in whole seconds
		KademliaIDSerializer.Instance.Serialize(item.Key, writer, context);
		WriteValue(item.Value, writer);
		writer.Write((uint)Math.Clamp(Math.Floor(item.Lifetime.TotalSeconds), 0, uint.MaxValue));
		writer.Write(item.IsCached);
	}

	/// <summary>Reads the fields, refusing a STORE without a value.</summary>
	protected override KademliaStoreRequest DeserializeBody(KademliaID senderID, KademliaID randomID, EndianBinaryReader reader, SerializationContext context) {
		// A STORE always carries a value
		var key = KademliaIDSerializer.Instance.Deserialize(reader, context);
		var value = ReadValue(reader) ?? throw new InvalidDataException("A STORE carries no value");
		return new KademliaStoreRequest {
			SenderID = senderID,
			RandomID = randomID,
			Key = key,
			Value = value,
			Lifetime = TimeSpan.FromSeconds(reader.ReadUInt32()),
			IsCached = reader.ReadBoolean()
		};
	}
}
