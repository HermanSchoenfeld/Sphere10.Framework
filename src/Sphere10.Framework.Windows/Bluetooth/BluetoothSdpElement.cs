// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Text;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>
/// One SDP data element as it was read: its type, the size index of its descriptor, and either its value's bytes in network order or the
/// elements it contains. <see cref="BluetoothSdpElementSerializer"/> reads and writes it unchanged.
/// </summary>
/// <param name="Type">The element's type.</param>
/// <param name="SizeIndex">The low three bits of the descriptor: 0 to 4 for a value of 1, 2, 4, 8 or 16 bytes (0 for nil), and 5, 6 or 7 for
/// a length in the next 1, 2 or 4 bytes.</param>
/// <param name="Data">The value's bytes, empty for nil, a sequence and an alternative.</param>
/// <param name="Elements">The contained elements of a sequence or an alternative, empty for the other types.</param>
public sealed record BluetoothSdpElement(BluetoothSdpElementType Type, byte SizeIndex, byte[] Data, BluetoothSdpElement[] Elements) {
	/// <summary>The value of an unsigned integer of up to eight bytes, or null.</summary>
	public ulong? UnsignedValue => Type == BluetoothSdpElementType.UnsignedInteger && Data.Length <= 8 ? ReadUnsigned(Data) : null;

	/// <summary>The value of a signed integer of up to eight bytes, or null.</summary>
	public long? SignedValue => Type == BluetoothSdpElementType.SignedInteger && Data.Length <= 8 ? ReadSigned(Data) : null;

	/// <summary>The value of a UUID, a short one expanded with the base UUID, or null.</summary>
	public Guid? UuidValue => Type == BluetoothSdpElementType.Uuid ? ReadUuid(Data) : null;

	/// <summary>The value of text or a URL, read as UTF-8, or null.</summary>
	public string TextValue => Type is BluetoothSdpElementType.Text or BluetoothSdpElementType.Url ? Encoding.UTF8.GetString(Data).TrimEnd('\0') : null;

	/// <summary>The value of a boolean, or null.</summary>
	public bool? BooleanValue => Type == BluetoothSdpElementType.Boolean && Data.Length == 1 ? Data[0] != 0 : null;

	/// <summary>A nil element.</summary>
	public static BluetoothSdpElement Nil() => new(BluetoothSdpElementType.Nil, 0, Array.Empty<byte>(), Array.Empty<BluetoothSdpElement>());

	/// <summary>An unsigned integer of one byte.</summary>
	public static BluetoothSdpElement Unsigned8(byte value) => Scalar(BluetoothSdpElementType.UnsignedInteger, 0, new[] { value });

	/// <summary>An unsigned integer of two bytes.</summary>
	public static BluetoothSdpElement Unsigned16(ushort value) => Scalar(BluetoothSdpElementType.UnsignedInteger, 1, EndianBitConverter.Big.GetBytes(value));

	/// <summary>An unsigned integer of four bytes.</summary>
	public static BluetoothSdpElement Unsigned32(uint value) => Scalar(BluetoothSdpElementType.UnsignedInteger, 2, EndianBitConverter.Big.GetBytes(value));

	/// <summary>A 16-bit UUID.</summary>
	public static BluetoothSdpElement Uuid16(ushort value) => Scalar(BluetoothSdpElementType.Uuid, 1, EndianBitConverter.Big.GetBytes(value));

	/// <summary>A 128-bit UUID.</summary>
	public static BluetoothSdpElement Uuid128(Guid value) => Scalar(BluetoothSdpElementType.Uuid, 4, WriteUuid(value));

	/// <summary>UTF-8 text, with a one-byte length when it fits and a two-byte length otherwise.</summary>
	public static BluetoothSdpElement Text(string value) {
		// The shortest length field that holds the text is chosen.
		var bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
		return new BluetoothSdpElement(BluetoothSdpElementType.Text, LengthSizeIndex(bytes.Length), bytes, Array.Empty<BluetoothSdpElement>());
	}

	/// <summary>A sequence of elements, with the shortest length field that holds them.</summary>
	public static BluetoothSdpElement Sequence(params BluetoothSdpElement[] elements) {
		// The length counts every contained element's whole encoding.
		var length = elements.Sum(element => BluetoothSdpElementSerializer.Instance.CalculateSize(element));
		return new BluetoothSdpElement(BluetoothSdpElementType.Sequence, LengthSizeIndex(length), Array.Empty<byte>(), elements);
	}

	/// <summary>The size index of a length field that holds the length: 5 for one byte, 6 for two and 7 for four.</summary>
	internal static byte LengthSizeIndex(long length) => length <= byte.MaxValue ? (byte)5 : length <= ushort.MaxValue ? (byte)6 : (byte)7;

	// A value element with no contained elements.
	private static BluetoothSdpElement Scalar(BluetoothSdpElementType type, byte sizeIndex, byte[] data)
		=> new(type, sizeIndex, data, Array.Empty<BluetoothSdpElement>());

	// An unsigned integer of up to eight bytes in network order.
	private static ulong ReadUnsigned(byte[] data) => data.Aggregate(0UL, (value, part) => (value << 8) | part);

	// A two's complement integer of up to eight bytes in network order, its sign taken from the first byte.
	private static long ReadSigned(byte[] data) {
		// An empty value is zero, and the shift extends the sign of a shorter one.
		if (data.Length == 0)
			return 0;
		var shift = 64 - data.Length * 8;
		return (long)(ReadUnsigned(data) << shift) >> shift;
	}

	// A UUID of 2, 4 or 16 bytes in network order; another length is not a UUID.
	private static Guid? ReadUuid(byte[] data) => data.Length switch {
		2 => BluetoothUuids.FromShort(EndianBitConverter.Big.ToUInt16(data)),
		4 => BluetoothUuids.FromShort(EndianBitConverter.Big.ToUInt32(data)),
		16 => new Guid(EndianBitConverter.Big.ToUInt32(data), EndianBitConverter.Big.ToUInt16(data, 4), EndianBitConverter.Big.ToUInt16(data, 6), data[8], data[9],
			data[10], data[11], data[12], data[13], data[14], data[15]),
		_ => null
	};

	// A 128-bit UUID in network order: the first three fields big-endian, the last eight bytes as they are.
	private static byte[] WriteUuid(Guid value) {
		// Guid keeps its first three fields little-endian in ToByteArray.
		var bytes = value.ToByteArray();
		var network = new byte[16];
		EndianBitConverter.Big.GetBytes(EndianBitConverter.Little.ToUInt32(bytes)).CopyTo(network, 0);
		EndianBitConverter.Big.GetBytes(EndianBitConverter.Little.ToUInt16(bytes, 4)).CopyTo(network, 4);
		EndianBitConverter.Big.GetBytes(EndianBitConverter.Little.ToUInt16(bytes, 6)).CopyTo(network, 6);
		Array.Copy(bytes, 8, network, 8, 8);
		return network;
	}
}
