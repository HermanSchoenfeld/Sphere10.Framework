// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Serializes the blocks a PCAPNG file is made of. Every block is framed alike: its type, its total length, its body and its total length
/// again. The body of a section header, an interface description, an enhanced packet and a simple packet is written and read field by
/// field. A block of any other type keeps its body's bytes as they are, in a <see cref="PcapngOtherBlock"/>.
/// </summary>
/// <remarks>
/// The byte order is the one of the block's section, which the supplied reader or writer carries. <see cref="ReadSectionByteOrder"/> finds
/// it from the first bytes of a section header. Deserialization needs a stream that can seek, because each body is read through a stream
/// bounded to it.
/// </remarks>
public sealed class PcapngBlockSerializer : ItemSerializerBase<PcapngBlock> {
	/// <summary>The first bytes of a block, which say what it is and how long: its type, its total length and, in a section header, the byte-order magic.</summary>
	public const int PrefixBytes = 3 * sizeof(uint);
	private readonly SectionHeaderSerializer _sectionHeaderSerializer;
	private readonly InterfaceDescriptionSerializer _interfaceDescriptionSerializer;
	private readonly EnhancedPacketSerializer _enhancedPacketSerializer;
	private readonly SimplePacketSerializer _simplePacketSerializer;

	/// <summary>Creates the serializers of the block bodies and of their options.</summary>
	public PcapngBlockSerializer() {
		// A damaged option ends the options of a section header and of a packet, whose block is still read. In an interface description it
		// refuses the block.
		var tolerantOptionsSerializer = new PcapngOptionsSerializer(true);
		_sectionHeaderSerializer = new SectionHeaderSerializer(tolerantOptionsSerializer);
		_interfaceDescriptionSerializer = new InterfaceDescriptionSerializer(new PcapngOptionsSerializer());
		_enhancedPacketSerializer = new EnhancedPacketSerializer(tolerantOptionsSerializer);
		_simplePacketSerializer = new SimplePacketSerializer();
	}

	/// <summary>The bytes every block takes besides its body: its type and its total length before the body, and the length again after it.</summary>
	public long OverheadSize => EnumSerializer<PcapngBlockType>.Instance.ConstantSize + PrimitiveSerializer<uint>.Instance.ConstantSize * 2;

	/// <summary>Calculates the block's total length, which is also the number the block records at both of its ends.</summary>
	public override long CalculateSize(SerializationContext context, PcapngBlock item) {
		// The body's size comes from the serializer of its kind, and a block of another type holds its body as bytes.
		return OverheadSize + item switch {
			PcapngSectionHeaderBlock sectionHeader => _sectionHeaderSerializer.CalculateSize(context, sectionHeader),
			PcapngInterfaceDescriptionBlock interfaceDescription => _interfaceDescriptionSerializer.CalculateSize(context, interfaceDescription),
			PcapngEnhancedPacketBlock enhancedPacket => _enhancedPacketSerializer.CalculateSize(context, enhancedPacket),
			PcapngSimplePacketBlock simplePacket => _simplePacketSerializer.CalculateSize(context, simplePacket),
			PcapngOtherBlock other => other.Body.Length,
			_ => throw new NotSupportedException($"A PCAPNG block of type {item.GetType().Name} has no serializer.")
		};
	}

	/// <summary>Writes the block's type, its total length, its body and the length again, in the writer's byte order.</summary>
	public override void Serialize(PcapngBlock item, EndianBinaryWriter writer, SerializationContext context) {
		// The length stands at both ends of the block, so that a file can be walked backwards as well as forwards.
		var totalLength = CalculateSize(context, item);
		Guard.Argument(totalLength % PcapngFormat.Alignment == 0, nameof(item), "The body of a PCAPNG block is a multiple of four bytes.");
		EnumSerializer<PcapngBlockType>.Instance.Serialize(item.Type, writer, context);
		PrimitiveSerializer<uint>.Instance.Serialize(checked((uint)totalLength), writer, context);

		// The body is written by the serializer of its kind.
		switch (item) {
			case PcapngSectionHeaderBlock sectionHeader:
				_sectionHeaderSerializer.Serialize(sectionHeader, writer, context);
				break;
			case PcapngInterfaceDescriptionBlock interfaceDescription:
				_interfaceDescriptionSerializer.Serialize(interfaceDescription, writer, context);
				break;
			case PcapngEnhancedPacketBlock enhancedPacket:
				_enhancedPacketSerializer.Serialize(enhancedPacket, writer, context);
				break;
			case PcapngSimplePacketBlock simplePacket:
				_simplePacketSerializer.Serialize(simplePacket, writer, context);
				break;
			case PcapngOtherBlock other:
				writer.Write(other.Body);
				break;
		}
		PrimitiveSerializer<uint>.Instance.Serialize((uint)totalLength, writer, context);
	}

	/// <summary>Reads one whole block and checks that it is framed as the format requires.</summary>
	public override PcapngBlock Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// A block is at least its frame, a whole number of 32-bit words and no longer than what the stream holds of it.
		var start = reader.BaseStream.Position;
		var type = EnumSerializer<PcapngBlockType>.Instance.Deserialize(reader, context);
		var totalLength = PrimitiveSerializer<uint>.Instance.Deserialize(reader, context);
		if (totalLength < OverheadSize || totalLength % PcapngFormat.Alignment != 0 || totalLength > reader.BaseStream.Length - start)
			throw new InvalidDataException("Invalid PCAPNG block length.");

		// The body is read through a stream bounded to it, so its serializer finds the end of the body as the end of its stream.
		var bodyStart = reader.BaseStream.Position;
		var bodyLength = totalLength - OverheadSize;
		PcapngBlock block;
		using (var bodyReader = new EndianBinaryReader(reader.BitConverter, reader.BaseStream.AsBounded(bodyStart, bodyLength, false, true), true))
			block = type switch {
				PcapngBlockType.SectionHeader => _sectionHeaderSerializer.Deserialize(bodyReader, context),
				PcapngBlockType.InterfaceDescription => _interfaceDescriptionSerializer.Deserialize(bodyReader, context),
				PcapngBlockType.EnhancedPacket => _enhancedPacketSerializer.Deserialize(bodyReader, context),
				PcapngBlockType.SimplePacket => _simplePacketSerializer.Deserialize(bodyReader, context),
				_ => new PcapngOtherBlock(type, bodyReader.ReadBytesOrThrow((int)bodyLength))
			};

		// Whatever the body's serializer left unread is passed over, and the length after the body must repeat the one before it.
		reader.BaseStream.Position = bodyStart + bodyLength;
		if (PrimitiveSerializer<uint>.Instance.Deserialize(reader, context) != totalLength)
			throw new InvalidDataException("PCAPNG block length trailer does not match.");
		return block;
	}

	/// <summary>Finds the byte order of the section whose header begins with these bytes. Returns null when they begin another block.</summary>
	/// <param name="prefix">The first <see cref="PrefixBytes"/> bytes of a block.</param>
	public static EndianBitConverter ReadSectionByteOrder(ReadOnlySpan<byte> prefix) {
		// A section header's type reads the same in both byte orders.
		Guard.Argument(prefix.Length >= PrefixBytes, nameof(prefix), "A block's first twelve bytes are needed.");
		if (EndianBitConverter.Little.ToUInt32(prefix) != (uint)PcapngBlockType.SectionHeader)
			return null;

		// The magic after the length reads differently in each order, which is how a section says which one it is in.
		return EndianBitConverter.Little.ToUInt32(prefix, 2 * sizeof(uint)) switch {
			PcapngFormat.ByteOrderMagic => EndianBitConverter.Little,
			PcapngFormat.SwappedByteOrderMagic => EndianBitConverter.Big,
			_ => throw new InvalidDataException("Invalid PCAPNG byte-order magic.")
		};
	}

	/// <summary>Reads the total length a block declares from its first bytes, so that a reader knows how much of the stream the block takes.</summary>
	/// <param name="prefix">The first <see cref="PrefixBytes"/> bytes of the block.</param>
	/// <param name="byteOrder">The byte order of the block's section.</param>
	public static uint ReadTotalLength(ReadOnlySpan<byte> prefix, EndianBitConverter byteOrder) {
		// The length follows the block's type.
		Guard.Argument(prefix.Length >= PrefixBytes, nameof(prefix), "A block's first twelve bytes are needed.");
		Guard.ArgumentNotNull(byteOrder, nameof(byteOrder));
		return byteOrder.ToUInt32(prefix, sizeof(uint));
	}

	#region Inner Types

	/// <summary>Encodes the body of a section header: the byte-order magic, the format's version, the section's length and its options.</summary>
	private sealed class SectionHeaderSerializer : ItemSerializerBase<PcapngSectionHeaderBlock> {
		private readonly PcapngOptionsSerializer _optionsSerializer;

		/// <summary>Takes the serializer of the options that end the body.</summary>
		public SectionHeaderSerializer(PcapngOptionsSerializer optionsSerializer) => _optionsSerializer = optionsSerializer;

		/// <summary>The bytes of the fields before the options, derived from the encodings that write them.</summary>
		private static long FixedSize
			=> PrimitiveSerializer<uint>.Instance.ConstantSize + PrimitiveSerializer<ushort>.Instance.ConstantSize * 2 + PrimitiveSerializer<long>.Instance.ConstantSize;

		/// <summary>Calculates the body's size: its fixed fields and its options.</summary>
		public override long CalculateSize(SerializationContext context, PcapngSectionHeaderBlock item)
			=> FixedSize + _optionsSerializer.CalculateSize(context, item.Options);

		/// <summary>Writes the magic, the version, the section's length and the options.</summary>
		public override void Serialize(PcapngSectionHeaderBlock item, EndianBinaryWriter writer, SerializationContext context) {
			// The magic is written in the writer's byte order, which is how a reader finds that order out.
			PrimitiveSerializer<uint>.Instance.Serialize(PcapngFormat.ByteOrderMagic, writer, context);
			PrimitiveSerializer<ushort>.Instance.Serialize(item.MajorVersion, writer, context);
			PrimitiveSerializer<ushort>.Instance.Serialize(item.MinorVersion, writer, context);
			PrimitiveSerializer<long>.Instance.Serialize(item.SectionLength, writer, context);
			_optionsSerializer.Serialize(item.Options, writer, context);
		}

		/// <summary>Reads the body and refuses one whose magic is not the format's number in the reader's byte order.</summary>
		public override PcapngSectionHeaderBlock Deserialize(EndianBinaryReader reader, SerializationContext context) {
			// Read in the section's own byte order the magic is the format's number. Anything else is the other order, or no section header.
			if (PcapngFormat.Remaining(reader) < FixedSize)
				throw new InvalidDataException("Truncated PCAPNG section header.");
			if (PrimitiveSerializer<uint>.Instance.Deserialize(reader, context) != PcapngFormat.ByteOrderMagic)
				throw new InvalidDataException("Invalid PCAPNG byte-order magic.");

			// The version, the section's length and the options follow in the order the format gives them.
			var majorVersion = PrimitiveSerializer<ushort>.Instance.Deserialize(reader, context);
			var minorVersion = PrimitiveSerializer<ushort>.Instance.Deserialize(reader, context);
			var sectionLength = PrimitiveSerializer<long>.Instance.Deserialize(reader, context);
			return new PcapngSectionHeaderBlock(majorVersion, minorVersion, sectionLength, _optionsSerializer.Deserialize(reader, context));
		}
	}

	/// <summary>Encodes the body of an interface description: the link type, two reserved bytes, the capture limit and the options.</summary>
	private sealed class InterfaceDescriptionSerializer : ItemSerializerBase<PcapngInterfaceDescriptionBlock> {
		private readonly PcapngOptionsSerializer _optionsSerializer;

		/// <summary>Takes the serializer of the options that end the body.</summary>
		public InterfaceDescriptionSerializer(PcapngOptionsSerializer optionsSerializer) => _optionsSerializer = optionsSerializer;

		/// <summary>The bytes of the fields before the options, derived from the encodings that write them.</summary>
		private static long FixedSize => PrimitiveSerializer<ushort>.Instance.ConstantSize * 2 + PrimitiveSerializer<uint>.Instance.ConstantSize;

		/// <summary>Calculates the body's size: its fixed fields and its options.</summary>
		public override long CalculateSize(SerializationContext context, PcapngInterfaceDescriptionBlock item)
			=> FixedSize + _optionsSerializer.CalculateSize(context, item.Options);

		/// <summary>Writes the link type, the reserved bytes, the capture limit and the options.</summary>
		public override void Serialize(PcapngInterfaceDescriptionBlock item, EndianBinaryWriter writer, SerializationContext context) {
			// Two reserved bytes, written as zero, stand between the link type and the capture limit.
			PrimitiveSerializer<ushort>.Instance.Serialize(item.LinkType, writer, context);
			PrimitiveSerializer<ushort>.Instance.Serialize(0, writer, context);
			PrimitiveSerializer<uint>.Instance.Serialize(item.SnapLength, writer, context);
			_optionsSerializer.Serialize(item.Options, writer, context);
		}

		/// <summary>Reads the body, passing over the reserved bytes.</summary>
		public override PcapngInterfaceDescriptionBlock Deserialize(EndianBinaryReader reader, SerializationContext context) {
			// Whatever a writer left in the reserved bytes is not part of the description.
			if (PcapngFormat.Remaining(reader) < FixedSize)
				throw new InvalidDataException("Truncated PCAPNG interface description.");
			var linkType = PrimitiveSerializer<ushort>.Instance.Deserialize(reader, context);
			PrimitiveSerializer<ushort>.Instance.Deserialize(reader, context);
			var snapLength = PrimitiveSerializer<uint>.Instance.Deserialize(reader, context);
			return new PcapngInterfaceDescriptionBlock(linkType, snapLength, _optionsSerializer.Deserialize(reader, context));
		}
	}

	/// <summary>Encodes the body of an enhanced packet: its interface, its time, its two lengths, its data and its options.</summary>
	private sealed class EnhancedPacketSerializer : ItemSerializerBase<PcapngEnhancedPacketBlock> {
		private readonly PcapngOptionsSerializer _optionsSerializer;

		/// <summary>Takes the serializer of the options that end the body.</summary>
		public EnhancedPacketSerializer(PcapngOptionsSerializer optionsSerializer) => _optionsSerializer = optionsSerializer;

		/// <summary>The bytes of the fields before the data, derived from the encoding that writes all five of them.</summary>
		private static long FixedSize => PrimitiveSerializer<uint>.Instance.ConstantSize * 5;

		/// <summary>Calculates the body's size: its fixed fields, its data with the zeros after it and its options.</summary>
		public override long CalculateSize(SerializationContext context, PcapngEnhancedPacketBlock item)
			=> FixedSize + PcapngFormat.Padded(item.Data.Length) + _optionsSerializer.CalculateSize(context, item.Options);

		/// <summary>Writes the interface, the time, the lengths, the data and the options.</summary>
		public override void Serialize(PcapngEnhancedPacketBlock item, EndianBinaryWriter writer, SerializationContext context) {
			// The time is written as its upper and then its lower half, each in the section's byte order.
			Guard.Argument(item.OriginalLength >= item.Data.Length, nameof(item), "A packet was at least as long on the network as what was captured of it.");
			PrimitiveSerializer<uint>.Instance.Serialize(item.InterfaceId, writer, context);
			PrimitiveSerializer<uint>.Instance.Serialize((uint)(item.Timestamp >> 32), writer, context);
			PrimitiveSerializer<uint>.Instance.Serialize((uint)item.Timestamp, writer, context);

			// The captured length is the length of the data, which zeros follow up to a multiple of four bytes.
			PrimitiveSerializer<uint>.Instance.Serialize((uint)item.Data.Length, writer, context);
			PrimitiveSerializer<uint>.Instance.Serialize(item.OriginalLength, writer, context);
			writer.Write(item.Data);
			PcapngFormat.WritePadding(item.Data.Length, writer);
			_optionsSerializer.Serialize(item.Options, writer, context);
		}

		/// <summary>Reads the body and refuses one that claims more captured bytes than it holds or than the packet had.</summary>
		public override PcapngEnhancedPacketBlock Deserialize(EndianBinaryReader reader, SerializationContext context) {
			// The fixed fields come first: where the packet was captured, when, and how much of it the block holds.
			if (PcapngFormat.Remaining(reader) < FixedSize)
				throw new InvalidDataException("Truncated PCAPNG enhanced packet.");
			var interfaceId = PrimitiveSerializer<uint>.Instance.Deserialize(reader, context);
			var timestampHigh = PrimitiveSerializer<uint>.Instance.Deserialize(reader, context);
			var timestampLow = PrimitiveSerializer<uint>.Instance.Deserialize(reader, context);
			var capturedLength = PrimitiveSerializer<uint>.Instance.Deserialize(reader, context);
			var originalLength = PrimitiveSerializer<uint>.Instance.Deserialize(reader, context);

			// A block holds no more of a packet than it has room for, and no more than the packet had.
			if (capturedLength > PcapngFormat.Remaining(reader) || capturedLength > originalLength)
				throw new InvalidDataException("Invalid PCAPNG captured packet length.");
			var timestamp = ((ulong)timestampHigh << 32) | timestampLow;
			var data = PcapngFormat.ReadPadded((int)capturedLength, reader);
			return new PcapngEnhancedPacketBlock(interfaceId, timestamp, data, originalLength, _optionsSerializer.Deserialize(reader, context));
		}
	}

	/// <summary>Encodes the body of a simple packet: the packet's length on the network and its data up to the end of the body.</summary>
	private sealed class SimplePacketSerializer : ItemSerializerBase<PcapngSimplePacketBlock> {
		/// <summary>Calculates the body's size: the length field and the data with the zeros after it.</summary>
		public override long CalculateSize(SerializationContext context, PcapngSimplePacketBlock item)
			=> PrimitiveSerializer<uint>.Instance.ConstantSize + PcapngFormat.Padded(item.Data.Length);

		/// <summary>Writes the packet's length on the network and its data.</summary>
		public override void Serialize(PcapngSimplePacketBlock item, EndianBinaryWriter writer, SerializationContext context) {
			// The block records no captured length, so the data simply runs to the end of the body.
			PrimitiveSerializer<uint>.Instance.Serialize(item.OriginalLength, writer, context);
			writer.Write(item.Data);
			PcapngFormat.WritePadding(item.Data.Length, writer);
		}

		/// <summary>Reads the packet's length on the network and everything after it as the data.</summary>
		public override PcapngSimplePacketBlock Deserialize(EndianBinaryReader reader, SerializationContext context) {
			// Where the packet ends within the data is for the reader of the section to say, from its first interface's capture limit.
			if (PcapngFormat.Remaining(reader) < PrimitiveSerializer<uint>.Instance.ConstantSize)
				throw new InvalidDataException("Invalid PCAPNG simple packet block.");
			var originalLength = PrimitiveSerializer<uint>.Instance.Deserialize(reader, context);
			return new PcapngSimplePacketBlock(originalLength, reader.ReadBytesOrThrow((int)PcapngFormat.Remaining(reader)));
		}
	}

	#endregion
}
