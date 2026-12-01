// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>What a device asks while it pairs with this computer, for the user to answer with a <see cref="WindowsBluetoothPairingAnswer"/>.</summary>
/// <param name="Device">The device, as Windows describes it when it asks.</param>
/// <param name="Method">How the pairing is confirmed.</param>
/// <param name="DeviceCapability">What the device can show and accept.</param>
/// <param name="Number">The six-digit number to compare (<see cref="BluetoothPairingMethod.NumericComparison"/>) or to type on the device
/// (<see cref="BluetoothPairingMethod.PasskeyNotification"/>); null for the other methods.</param>
public sealed record WindowsBluetoothPairingRequest(WindowsBluetoothDevice Device, BluetoothPairingMethod Method, BluetoothIoCapability DeviceCapability, uint? Number) {
	/// <summary>Whether the request has a number the user should check or type: a numeric comparison with a device that has a display, or a
	/// passkey to type on the device. A device with no display or input pairs without one ("just works").</summary>
	public bool ShowsNumber => Number.HasValue
		&& (Method == BluetoothPairingMethod.PasskeyNotification || DeviceCapability is BluetoothIoCapability.DisplayOnly or BluetoothIoCapability.DisplayYesNo);
}
