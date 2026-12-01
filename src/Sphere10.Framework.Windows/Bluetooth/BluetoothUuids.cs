// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>The Bluetooth base UUID, the short UUIDs that stand for it, and the protocol and service UUIDs this library reads.</summary>
public static class BluetoothUuids {
	/// <summary>00000000-0000-1000-8000-00805F9B34FB. A 16-bit or 32-bit UUID is this UUID with its value in the first 32 bits.</summary>
	public static readonly Guid Base = new("00000000-0000-1000-8000-00805F9B34FB");

	/// <summary>The L2CAP protocol (0x0100), whose parameter in a protocol descriptor is the PSM.</summary>
	public static readonly Guid L2capProtocol = FromShort(0x0100);

	/// <summary>The RFCOMM protocol (0x0003), whose parameter in a protocol descriptor is the channel.</summary>
	public static readonly Guid RfcommProtocol = FromShort(0x0003);

	/// <summary>The Serial Port service class (0x1101), which Windows' Bluetooth COM ports carry.</summary>
	public static readonly Guid SerialPortService = FromShort(0x1101);

	/// <summary>The UUID a 16-bit or 32-bit short UUID stands for.</summary>
	public static Guid FromShort(uint value) => new(value, 0x0000, 0x1000, 0x80, 0x00, 0x00, 0x80, 0x5F, 0x9B, 0x34, 0xFB);

	/// <summary>The short value of a UUID that is the base UUID with a value in its first 32 bits, such as 0x110B for Audio Sink.</summary>
	public static bool TryGetShort(Guid uuid, out uint value) {
		// Every byte after the first four must be the base UUID's.
		var bytes = uuid.ToByteArray();
		var baseBytes = Base.ToByteArray();
		value = 0;
		for (var index = 4; index < bytes.Length; index++)
			if (bytes[index] != baseBytes[index])
				return false;

		// Guid keeps its first field in the machine's order, which ToByteArray writes little-endian.
		value = EndianBitConverter.Little.ToUInt32(bytes);
		return true;
	}
}
