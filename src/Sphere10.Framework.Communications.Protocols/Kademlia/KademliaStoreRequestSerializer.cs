// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// Serializes a <see cref="KademliaStoreRequest"/> as the key, the value as its length in four bytes and its bytes, the lifetime in whole seconds
/// and the cached flag.
/// </summary>
public sealed class KademliaStoreRequestSerializer : KademliaMessageSerializerBase<KademliaStoreRequest> {
	private readonly ByteArraySerializer _valueSerializer;

	/// <summary>Creates the serializer of the value the request carries.</summary>
	public KademliaStoreRequestSerializer() {
		// The value's length takes four bytes, and the serializer refuses a length the message does not hold before it allocates the value
		_valueSerializer = new ByteArraySerializer(SizeDescriptorStrategy.UseUInt32);
	}

	/// <summary>The key, the length-prefixed value, four bytes of lifetime and the flag.</summary>
	protected override long CalculateBodySize(SerializationContext context, KademliaStoreRequest item)
		=> KademliaIDSerializer.Instance.ConstantSize + _valueSerializer.CalculateSize(context, item.Value) + PrimitiveSerializer<uint>.Instance.ConstantSize
			+ PrimitiveSerializer<bool>.Instance.ConstantSize;

	/// <summary>Writes the key, the value, the lifetime and the flag.</summary>
	protected override void SerializeBody(KademliaStoreRequest item, EndianBinaryWriter writer, SerializationContext context) {
		// The lifetime travels in whole seconds
		KademliaIDSerializer.Instance.Serialize(item.Key, writer, context);
		_valueSerializer.Serialize(item.Value, writer, context);
		PrimitiveSerializer<uint>.Instance.Serialize((uint)Math.Clamp(Math.Floor(item.Lifetime.TotalSeconds), 0, uint.MaxValue), writer, context);
		PrimitiveSerializer<bool>.Instance.Serialize(item.IsCached, writer, context);
	}

	/// <summary>Reads the key, the value, the lifetime and the flag.</summary>
	protected override KademliaStoreRequest DeserializeBody(EndianBinaryReader reader, SerializationContext context) {
		// A STORE always carries a value, which may be empty
		var key = KademliaIDSerializer.Instance.Deserialize(reader, context);
		var value = _valueSerializer.Deserialize(reader, context);
		var lifetime = TimeSpan.FromSeconds(PrimitiveSerializer<uint>.Instance.Deserialize(reader, context));
		return new KademliaStoreRequest { Key = key, Value = value, Lifetime = lifetime, IsCached = PrimitiveSerializer<bool>.Instance.Deserialize(reader, context) };
	}
}
