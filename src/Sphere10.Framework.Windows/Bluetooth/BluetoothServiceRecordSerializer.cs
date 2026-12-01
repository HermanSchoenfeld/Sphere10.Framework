// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using System.Linq;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>
/// Serializes a service record as SDP sends it: one sequence that alternates each attribute's 16-bit identifier with its value. SDP is
/// big-endian, so read and write it with <see cref="EndianBitConverter.Big"/>.
/// </summary>
/// <remarks>The attributes are read and written unchanged by the element serializer; the sequence around them is written with the
/// shortest length field that holds them.</remarks>
public sealed class BluetoothServiceRecordSerializer : ItemSerializerBase<BluetoothServiceRecord> {
	private readonly BluetoothSdpElementSerializer _elementSerializer = BluetoothSdpElementSerializer.Instance;

	/// <summary>The serializer, which holds no state.</summary>
	public static BluetoothServiceRecordSerializer Instance { get; } = new();

	/// <summary>Calculates the record's bytes: the sequence and every identifier and value in it.</summary>
	public override long CalculateSize(SerializationContext context, BluetoothServiceRecord item) => _elementSerializer.CalculateSize(context, ToSequence(item));

	/// <summary>Writes the record as one sequence.</summary>
	public override void Serialize(BluetoothServiceRecord item, EndianBinaryWriter writer, SerializationContext context)
		=> _elementSerializer.Serialize(ToSequence(item), writer, context);

	/// <summary>Reads a record. Anything but a sequence of identifier and value pairs fails with an <see cref="InvalidDataException"/>.</summary>
	public override BluetoothServiceRecord Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// A record is one sequence with an even number of elements.
		var sequence = _elementSerializer.Deserialize(reader, context);
		if (sequence.Type != BluetoothSdpElementType.Sequence || sequence.Elements.Length % 2 != 0)
			throw new InvalidDataException("An SDP service record is a sequence of attribute identifiers and values.");

		// Each identifier is a 16-bit unsigned integer followed by its value.
		var attributes = new BluetoothSdpAttribute[sequence.Elements.Length / 2];
		for (var index = 0; index < attributes.Length; index++) {
			var id = sequence.Elements[index * 2];
			if (id.Type != BluetoothSdpElementType.UnsignedInteger || id.Data.Length != 2)
				throw new InvalidDataException("An SDP attribute identifier is a 16-bit unsigned integer.");
			attributes[index] = new BluetoothSdpAttribute((ushort)id.UnsignedValue.Value, sequence.Elements[index * 2 + 1]);
		}
		return new BluetoothServiceRecord(attributes);
	}

	// The sequence that alternates identifiers and values.
	private static BluetoothSdpElement ToSequence(BluetoothServiceRecord item)
		=> BluetoothSdpElement.Sequence(item.Attributes.SelectMany(attribute => new[] { BluetoothSdpElement.Unsigned16(attribute.Id), attribute.Value }).ToArray());
}
