// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>A device's class of device, the 24 bits a device announces about itself: its major class, its minor class within that, and the
/// services it offers.</summary>
/// <param name="Value">The 24 bits as Windows gives them.</param>
public readonly record struct BluetoothClassOfDevice(uint Value) {
	/// <summary>The kind of device, from bits 8 to 12.</summary>
	public BluetoothMajorDeviceClass MajorClass => (BluetoothMajorDeviceClass)((Value >> 8) & 0x1F);

	/// <summary>The kind of device within its major class, from bits 2 to 7. What a number means depends on the major class; for a peripheral
	/// the top two bits say keyboard or pointing device and the rest the kind of device.</summary>
	public byte MinorClass => (byte)((Value >> 2) & 0x3F);

	/// <summary>The services the device announces, from bits 13 to 23.</summary>
	public BluetoothServiceClasses ServiceClasses => (BluetoothServiceClasses)(Value & 0xFFE000);
}
