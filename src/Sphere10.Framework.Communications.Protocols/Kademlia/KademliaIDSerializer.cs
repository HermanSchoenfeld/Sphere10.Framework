// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaID"/> as its 20 big-endian bytes.</summary>
public sealed class KademliaIDSerializer : ConstantSizeItemSerializerBase<KademliaID> {
	/// <summary>Creates a serializer of 20-byte identifiers.</summary>
	public KademliaIDSerializer()
		: base(KademliaID.ByteLength, false) {
	}

	/// <summary>The shared instance, which keeps no state.</summary>
	public static KademliaIDSerializer Instance { get; } = new();

	/// <summary>Writes the identifier's 20 big-endian bytes.</summary>
	public override void Serialize(KademliaID item, EndianBinaryWriter writer, SerializationContext context) => writer.Write(item.ToByteArray());

	/// <summary>Reads an identifier from 20 big-endian bytes.</summary>
	public override KademliaID Deserialize(EndianBinaryReader reader, SerializationContext context) => new(reader.ReadBytesOrThrow(KademliaID.ByteLength));
}
