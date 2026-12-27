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

public class SizeDescriptorSerializer : SizeDescriptorSizer, IItemSerializer<long> {

	/// <summary>
	/// The most items that a reader reserves for a count that the stream cannot vouch for. Beyond it a collection grows as its items arrive, so a count
	/// that a damaged or hostile stream announces reserves no more memory than the items that follow it.
	/// </summary>
	internal const int UnvouchedReservation = 4096;

	public SizeDescriptorSerializer() : this(SizeDescriptorStrategy.UseCVarInt) {
	}

	public SizeDescriptorSerializer(SizeDescriptorStrategy sizeDescriptorStrategy) : base(sizeDescriptorStrategy) {
	}

	public override bool SupportsNull => false;

	public void Serialize(long item, EndianBinaryWriter writer, SerializationContext context) {
		var startPos = writer.BaseStream.Position;
		switch (SizeDescriptorStrategy) {
			case SizeDescriptorStrategy.UseVarInt:
				VarInt.Write(unchecked((ulong)item), writer.BaseStream);
				break;
			case SizeDescriptorStrategy.UseCVarInt:
				CVarInt.Write(unchecked((ulong)item), writer.BaseStream);
				break;
			case SizeDescriptorStrategy.UseULong:
				writer.Write(item);
				break;
			case SizeDescriptorStrategy.UseUInt32:
				if (item > uint.MaxValue)
					throw new ArgumentOutOfRangeException(nameof(item), $"Size descriptor for {item} is too large to be serialized as a UInt32");
				writer.Write((uint)item);
				break;
			case SizeDescriptorStrategy.UseUInt16:
				if (item > ushort.MaxValue)
					throw new ArgumentOutOfRangeException(nameof(item), $"Size descriptor for {item} is too large to be serialized as a UInt16");
				writer.Write((ushort)item);
				break;
			case SizeDescriptorStrategy.UseByte:
				if (item > byte.MaxValue)
					throw new ArgumentOutOfRangeException(nameof(item), $"Size descriptor for {item} is too large to be serialized as a Byte");
				writer.Write((byte)item);
				break;
			default:
				throw new ArgumentOutOfRangeException();
		}
	}
	public long Deserialize(EndianBinaryReader reader, SerializationContext context)
		=> SizeDescriptorStrategy switch {
			SizeDescriptorStrategy.UseVarInt => unchecked((long)VarInt.Read(reader.BaseStream)),
			SizeDescriptorStrategy.UseCVarInt => unchecked((long)CVarInt.Read(reader.BaseStream)),
			SizeDescriptorStrategy.UseULong => reader.ReadInt64(),
			SizeDescriptorStrategy.UseUInt32 => reader.ReadUInt32(),
			SizeDescriptorStrategy.UseUInt16 => reader.ReadUInt16(),
			SizeDescriptorStrategy.UseByte => reader.ReadByte(),
			_ => throw new ArgumentOutOfRangeException()
		};

	/// <summary>Reads a length in bytes or items that the stream announces for an array, and refuses one that no array can have.</summary>
	/// <exception cref="InvalidDataException">The length is negative or beyond the longest array.</exception>
	internal int DeserializeLength(EndianBinaryReader reader, SerializationContext context) {
		// The descriptor holds whatever the stream holds, which need not be a length at all
		var length = Deserialize(reader, context);
		if (length < 0 || length > Array.MaxLength)
			throw new InvalidDataException($"The stream announces a length of {length}, which no array can have");
		return (int)length;
	}

	/// <summary>
	/// Reads a count of items that the stream announces, and refuses one that the bytes left in the stream cannot hold. The stream can speak against a
	/// count only when it knows its length and every item takes at least <paramref name="minimumItemSize"/> bytes.
	/// </summary>
	/// <param name="minimumItemSize">The fewest bytes that one item takes, which is <see cref="IItemSizer.MinimumSize"/> of its serializer.</param>
	/// <param name="reservable">
	/// The items that may be reserved before any has been read. This is the count itself when the stream is known to hold that many items, and otherwise
	/// at most <see cref="UnvouchedReservation"/>.
	/// </param>
	/// <exception cref="InvalidDataException">The count is negative, or the stream holds fewer bytes than that many items take.</exception>
	internal long DeserializeCount(EndianBinaryReader reader, SerializationContext context, long minimumItemSize, out long reservable) {
		// The descriptor holds whatever the stream holds, which need not be a count at all
		var count = Deserialize(reader, context);
		if (count < 0)
			throw new InvalidDataException($"The stream announces a count of {count} items");

		// A stream that knows its length vouches for a count of items that each take a known share of it
		if (minimumItemSize > 0 && reader.TryGetBytesLeft(out var bytesLeft)) {
			if (count > bytesLeft / minimumItemSize)
				throw new InvalidDataException($"The stream announces {count} items of at least {minimumItemSize} bytes each and holds {bytesLeft} bytes");
			reservable = count;
			return count;
		}

		// Nothing vouches for the count, so only a first step of it is reserved
		reservable = Math.Min(count, UnvouchedReservation);
		return count;
	}

}

