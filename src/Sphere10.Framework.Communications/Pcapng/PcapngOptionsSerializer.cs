// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.IO;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Serializes the options that end the body of a PCAPNG block. Each option is its code, the length of its value and the value followed by
/// zeros up to a multiple of four bytes, and the end-of-options marker follows the last one. A block without options writes nothing, not
/// even the marker.
/// </summary>
/// <remarks>
/// Deserialization reads up to the marker or to the end of the reader's stream, whichever comes first, so that stream must end where the
/// block's body ends. <see cref="PcapngBlockSerializer"/> bounds it so.
/// </remarks>
public sealed class PcapngOptionsSerializer : ItemSerializerBase<PcapngOption[]> {
	private readonly bool _ignoreOverrun;

	/// <summary>Creates the serializer and chooses what it does with an option that does not fit its block.</summary>
	/// <param name="ignoreOverrun">True when an option whose value would run beyond the body ends the options, leaving it and whatever follows
	/// unread. False when such an option is refused with an <see cref="InvalidDataException"/>.</param>
	public PcapngOptionsSerializer(bool ignoreOverrun = false) => _ignoreOverrun = ignoreOverrun;

	/// <summary>The bytes before an option's value: its code and the length of the value. The end-of-options marker is these bytes alone.</summary>
	private static long HeaderSize => PrimitiveSerializer<ushort>.Instance.ConstantSize * 2;

	/// <summary>Calculates the bytes the options take: none for no options, otherwise every option with its zeros and the marker after them.</summary>
	public override long CalculateSize(SerializationContext context, PcapngOption[] item) {
		// Options and the marker that ends them are written together or not at all.
		if (item.Length == 0)
			return 0;
		var size = HeaderSize;
		foreach (var option in item)
			size += HeaderSize + PcapngFormat.Padded(option.Value.Length);
		return size;
	}

	/// <summary>Writes each option and then the end-of-options marker, in the writer's byte order.</summary>
	public override void Serialize(PcapngOption[] item, EndianBinaryWriter writer, SerializationContext context) {
		// A block without options ends with its fixed fields.
		if (item.Length == 0)
			return;

		// The value's own bytes are written as they are, and only the code and the length take the section's byte order.
		foreach (var option in item) {
			Guard.Argument(option.Code != PcapngOption.EndOfOptions, nameof(item), "The end-of-options marker is written by the serializer and cannot be an option.");
			Guard.Argument(option.Value.Length <= PcapngOption.MaximumValueBytes, nameof(item), "An option's value holds at most 65,535 bytes.");
			PrimitiveSerializer<ushort>.Instance.Serialize(option.Code, writer, context);
			PrimitiveSerializer<ushort>.Instance.Serialize((ushort)option.Value.Length, writer, context);
			writer.Write(option.Value);
			PcapngFormat.WritePadding(option.Value.Length, writer);
		}

		// The marker is an option of code zero without a value.
		PrimitiveSerializer<ushort>.Instance.Serialize(PcapngOption.EndOfOptions, writer, context);
		PrimitiveSerializer<ushort>.Instance.Serialize(0, writer, context);
	}

	/// <summary>Reads the options up to the end-of-options marker or the end of the block's body.</summary>
	public override PcapngOption[] Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// A writer may leave the marker out, so the end of the body ends the options as well.
		var options = new List<PcapngOption>();
		while (PcapngFormat.Remaining(reader) >= HeaderSize) {
			// An option of code zero is the marker, whatever length it claims.
			var code = PrimitiveSerializer<ushort>.Instance.Deserialize(reader, context);
			var length = PrimitiveSerializer<ushort>.Instance.Deserialize(reader, context);
			if (code == PcapngOption.EndOfOptions)
				break;

			// A value that claims more bytes than the body has left is damage. Whether it ends the options or the read was chosen at construction.
			if (length > PcapngFormat.Remaining(reader)) {
				if (_ignoreOverrun)
					break;
				throw new InvalidDataException("A PCAPNG option is longer than what is left of its block.");
			}
			options.Add(new PcapngOption(code, PcapngFormat.ReadPadded(length, reader)));
		}
		return options.ToArray();
	}
}
