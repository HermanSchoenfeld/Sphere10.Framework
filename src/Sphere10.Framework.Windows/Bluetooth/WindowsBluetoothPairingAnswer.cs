// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>The user's answer to a <see cref="WindowsBluetoothPairingRequest"/>.</summary>
/// <param name="Accepted">Whether the pairing goes ahead.</param>
/// <param name="Pin">The PIN for a <see cref="BluetoothPairingMethod.Legacy"/> request: 1 to 16 characters, sent as their bytes in UTF-8.</param>
/// <param name="Passkey">The six-digit passkey the device shows, for a <see cref="BluetoothPairingMethod.Passkey"/> request.</param>
public sealed record WindowsBluetoothPairingAnswer(bool Accepted, string Pin = null, uint? Passkey = null) {
	/// <summary>The longest PIN, in bytes.</summary>
	public const int MaximumPinBytes = 16;

	/// <summary>The largest passkey, which has six digits.</summary>
	public const uint MaximumPasskey = 999999;

	/// <summary>The pairing goes ahead: the numbers match, or the passkey was typed on the device.</summary>
	public static WindowsBluetoothPairingAnswer Accept() => new(true);

	/// <summary>The pairing is refused.</summary>
	public static WindowsBluetoothPairingAnswer Reject() => new(false);

	/// <summary>The pairing goes ahead with this PIN.</summary>
	public static WindowsBluetoothPairingAnswer WithPin(string pin) => new(true, pin);

	/// <summary>The pairing goes ahead with the passkey the device shows.</summary>
	public static WindowsBluetoothPairingAnswer WithPasskey(uint passkey) => new(true, null, passkey);
}
