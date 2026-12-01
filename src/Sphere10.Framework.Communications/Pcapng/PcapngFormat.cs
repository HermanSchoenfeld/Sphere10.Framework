// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications;

/// <summary>
/// What the PCAPNG serializers share of the file format: the byte-order magic of a section header, and the rule that every block body,
/// option value and packet is followed by zeros up to a multiple of four bytes.
/// </summary>
internal static class PcapngFormat {
	/// <summary>What a section header holds after its length, read in the section's own byte order.</summary>
	public const uint ByteOrderMagic = 0x1A2B3C4D;

	/// <summary><see cref="ByteOrderMagic"/> as it reads in the other byte order.</summary>
	public const uint SwappedByteOrderMagic = 0x4D3C2B1A;

	/// <summary>The number of bytes every length in the file is a multiple of.</summary>
	public const int Alignment = 4;

	/// <summary>The bytes a value of this length takes in the file, where zeros follow it up to a multiple of four.</summary>
	public static long Padded(long length) => (length + Alignment - 1) & ~(Alignment - 1L);

	/// <summary>The bytes between the reader's position and the end of its stream, which is where a block's body ends.</summary>
	public static long Remaining(EndianBinaryReader reader) => reader.BaseStream.Length - reader.BaseStream.Position;

	/// <summary>Writes the zeros that follow a value of this length.</summary>
	public static void WritePadding(long length, EndianBinaryWriter writer) {
		// At most three zeros bring the value to the next multiple of four.
		Span<byte> zeros = stackalloc byte[Alignment];
		zeros.Clear();
		writer.Write(zeros[..(int)(Padded(length) - length)]);
	}

	/// <summary>Reads a value of this length and passes over the zeros that follow it.</summary>
	public static byte[] ReadPadded(int length, EndianBinaryReader reader) {
		// The zeros are passed over without reading them, because a body that ends right after its last value has none left to read.
		var value = reader.ReadBytesOrThrow(length);
		reader.BaseStream.Position += Padded(length) - length;
		return value;
	}
}
