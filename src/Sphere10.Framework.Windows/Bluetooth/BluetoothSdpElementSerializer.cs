// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>
/// Serializes one SDP data element: a descriptor byte holding the type and the size index, a length field of 1, 2 or 4 bytes for the
/// variable types, then the value or the contained elements (Bluetooth Core, Vol 3, Part B, 3). SDP is big-endian, so read and write it
/// with <see cref="EndianBitConverter.Big"/>.
/// </summary>
/// <remarks>An element is read as it was written, keeping its size index, so writing it back gives the same bytes. Contained elements may
/// nest at most <see cref="MaximumDepth"/> deep. Damaged data fails with an <see cref="InvalidDataException"/>.</remarks>
public sealed class BluetoothSdpElementSerializer : ItemSerializerBase<BluetoothSdpElement> {
	/// <summary>How deep sequences and alternatives may nest.</summary>
	public const int MaximumDepth = 32;

	/// <summary>The serializer, which holds no state.</summary>
	public static BluetoothSdpElementSerializer Instance { get; } = new();

	/// <summary>The bytes of the descriptor.</summary>
	private static long DescriptorSize => PrimitiveSerializer<byte>.Instance.ConstantSize;

	/// <summary>Calculates the element's bytes: its descriptor, its length field and its content.</summary>
	public override long CalculateSize(SerializationContext context, BluetoothSdpElement item)
		=> DescriptorSize + LengthFieldSize(item.SizeIndex) + ContentSize(context, item);

	/// <summary>Writes the element in the writer's byte order, which for SDP is big-endian.</summary>
	public override void Serialize(BluetoothSdpElement item, EndianBinaryWriter writer, SerializationContext context) {
		// The descriptor's size index must fit the element's type and value.
		Validate(item);
		PrimitiveSerializer<byte>.Instance.Serialize((byte)(((byte)item.Type << 3) | item.SizeIndex), writer, context);

		// A variable element states its content's length in the field its size index chose.
		var content = ContentSize(context, item);
		switch (item.SizeIndex) {
			case 5:
				PrimitiveSerializer<byte>.Instance.Serialize(checked((byte)content), writer, context);
				break;
			case 6:
				PrimitiveSerializer<ushort>.Instance.Serialize(checked((ushort)content), writer, context);
				break;
			case 7:
				PrimitiveSerializer<uint>.Instance.Serialize(checked((uint)content), writer, context);
				break;
		}

		// A sequence or an alternative holds its elements, and every other type its value's bytes.
		if (IsContainer(item.Type))
			foreach (var element in item.Elements)
				Serialize(element, writer, context);
		else
			writer.Write(item.Data);
	}

	/// <summary>Reads one element and every element it contains.</summary>
	public override BluetoothSdpElement Deserialize(EndianBinaryReader reader, SerializationContext context) => Read(reader, context, 0);

	// Reads one element at a depth of nesting.
	private static BluetoothSdpElement Read(EndianBinaryReader reader, SerializationContext context, int depth) {
		// The descriptor names the type and how the size is given.
		if (depth > MaximumDepth)
			throw new InvalidDataException($"SDP elements nest more than {MaximumDepth} deep.");
		Require(reader, DescriptorSize);
		var descriptor = PrimitiveSerializer<byte>.Instance.Deserialize(reader, context);
		var type = (BluetoothSdpElementType)(descriptor >> 3);
		var sizeIndex = (byte)(descriptor & 0x07);
		if (!Enum.IsDefined(type))
			throw new InvalidDataException($"SDP element type {(byte)type} is reserved.");

		// A fixed size follows from the size index, and a variable one is read from the length field.
		long length = sizeIndex switch {
			0 => type == BluetoothSdpElementType.Nil ? 0 : 1,
			1 => 2,
			2 => 4,
			3 => 8,
			4 => 16,
			_ => ReadLength(reader, context, sizeIndex)
		};
		Require(reader, length);

		// The contained elements of a sequence or an alternative fill its length exactly.
		if (IsContainer(type)) {
			var elements = new List<BluetoothSdpElement>();
			var end = reader.BaseStream.Position + length;
			while (reader.BaseStream.Position < end)
				elements.Add(Read(reader, context, depth + 1));
			if (reader.BaseStream.Position != end)
				throw new InvalidDataException("An SDP element runs beyond the sequence that contains it.");
			var container = new BluetoothSdpElement(type, sizeIndex, Array.Empty<byte>(), elements.ToArray());
			Validate(container);
			return container;
		}

		// Every other type holds its value's bytes.
		var element = new BluetoothSdpElement(type, sizeIndex, reader.ReadBytesOrThrow((int)length), Array.Empty<BluetoothSdpElement>());
		Validate(element);
		return element;
	}

	// The bytes of the length field a size index chooses.
	private static long LengthFieldSize(byte sizeIndex) => sizeIndex switch {
		5 => PrimitiveSerializer<byte>.Instance.ConstantSize,
		6 => PrimitiveSerializer<ushort>.Instance.ConstantSize,
		7 => PrimitiveSerializer<uint>.Instance.ConstantSize,
		_ => 0
	};

	// The bytes of the content: the contained elements of a container, otherwise the value.
	private long ContentSize(SerializationContext context, BluetoothSdpElement item)
		=> IsContainer(item.Type) ? item.Elements.Sum(element => CalculateSize(context, element)) : item.Data.Length;

	// Whether the type holds elements rather than a value.
	private static bool IsContainer(BluetoothSdpElementType type) => type is BluetoothSdpElementType.Sequence or BluetoothSdpElementType.Alternative;

	// Reads the length field a size index of 5, 6 or 7 chose, once enough bytes are left for it.
	private static long ReadLength(EndianBinaryReader reader, SerializationContext context, byte sizeIndex) {
		// A truncated field is damage, not the end of the stream.
		Require(reader, LengthFieldSize(sizeIndex));
		return sizeIndex switch {
			5 => PrimitiveSerializer<byte>.Instance.Deserialize(reader, context),
			6 => PrimitiveSerializer<ushort>.Instance.Deserialize(reader, context),
			_ => PrimitiveSerializer<uint>.Instance.Deserialize(reader, context)
		};
	}

	// Refuses a read of more bytes than the stream has left.
	private static void Require(EndianBinaryReader reader, long bytes) {
		// The length was read from the data, so it is checked before anything is allocated.
		if (bytes > reader.BaseStream.Length - reader.BaseStream.Position)
			throw new InvalidDataException("An SDP element is longer than the data that holds it.");
	}

	// Checks that a size index fits its type and its value, as the specification allows them.
	private static void Validate(BluetoothSdpElement item) {
		// Fixed sizes are 1, 2, 4, 8 or 16 bytes; nil has none and a UUID takes 2, 4 or 16.
		var valid = item.Type switch {
			BluetoothSdpElementType.Nil => item.SizeIndex == 0 && item.Data.Length == 0,
			BluetoothSdpElementType.Boolean => item.SizeIndex == 0 && item.Data.Length == 1,
			BluetoothSdpElementType.UnsignedInteger or BluetoothSdpElementType.SignedInteger => item.SizeIndex <= 4 && item.Data.Length == 1 << item.SizeIndex,
			BluetoothSdpElementType.Uuid => item.SizeIndex is 1 or 2 or 4 && item.Data.Length == 1 << item.SizeIndex,
			_ => item.SizeIndex >= 5
		};
		if (!valid)
			throw new InvalidDataException($"An SDP {item.Type} element cannot have size index {item.SizeIndex} with {item.Data.Length} bytes.");
	}
}
