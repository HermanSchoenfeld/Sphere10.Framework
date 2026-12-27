// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;

namespace Sphere10.Framework;

/// <summary>
/// Serializes a byte array as its length followed by its bytes. Reading trusts the length only as far as the stream holds that many bytes: a length
/// beyond them is refused before an array of that length is allocated, so a damaged or hostile stream cannot make a reader reserve memory.
/// </summary>
public class ByteArraySerializer : ItemSerializerBase<byte[]> {
	private readonly SizeDescriptorSerializer _sizeSerializer;

	/// <summary>Creates a serializer that writes the length as <paramref name="sizeDescriptorStrategy"/> describes.</summary>
	public ByteArraySerializer(SizeDescriptorStrategy sizeDescriptorStrategy = SizeDescriptorStrategy.UseCVarInt) {
		_sizeSerializer = new SizeDescriptorSerializer(sizeDescriptorStrategy);
	}

	/// <summary>The serializer that writes the length as a compact variable-length integer.</summary>
	public static ByteArraySerializer Instance { get; } = new();

	/// <summary>The bytes that an empty array takes, which are those of its length.</summary>
	internal override long MinimumSize => _sizeSerializer.MinimumSize;

	/// <inheritdoc />
	public override long CalculateSize(SerializationContext context, byte[] item)
		=> _sizeSerializer.CalculateSize(context, item.Length) + item.Length;

	/// <inheritdoc />
	public override void Serialize(byte[] item, EndianBinaryWriter writer, SerializationContext context) {
		_sizeSerializer.Serialize(item.Length, writer, context);
		writer.Write(item);
	}

	/// <inheritdoc />
	/// <exception cref="InvalidDataException">The stream holds fewer bytes than the length it announces, or announces a length no array can have.</exception>
	public override byte[] Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// The length is whatever the stream announces, so a stream that knows its length is asked at once whether the bytes are there
		var length = _sizeSerializer.DeserializeLength(reader, context);
		if (reader.TryGetBytesLeft(out var bytesLeft) && length > bytesLeft)
			throw new InvalidDataException($"The stream announces a byte array of {length} bytes and holds {bytesLeft}");

		// The reader reserves the array only as far as bytes arrive, which is how a stream that cannot tell its length is read
		var bytes = reader.ReadBytes(length);
		if (bytes.Length != length)
			throw new InvalidDataException($"The stream announces a byte array of {length} bytes and ended after {bytes.Length}");
		return bytes;
	}

}

