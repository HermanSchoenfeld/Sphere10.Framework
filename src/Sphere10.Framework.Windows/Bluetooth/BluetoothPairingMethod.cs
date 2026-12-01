// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>How a device asks for a pairing to be confirmed. The values are Windows' own.</summary>
public enum BluetoothPairingMethod {
	/// <summary>An older device asks for a PIN, which both sides enter.</summary>
	[Description("PIN")]
	Legacy = 1,

	/// <summary>The keys were exchanged by another channel, such as NFC.</summary>
	[Description("Out Of Band")]
	OutOfBand = 2,

	/// <summary>Both sides show the same six-digit number and the user confirms that they match. A device with no display or buttons asks
	/// the same way and its number is not shown ("just works").</summary>
	[Description("Numeric Comparison")]
	NumericComparison = 3,

	/// <summary>This computer shows a six-digit passkey for the user to type on the device.</summary>
	[Description("Passkey Notification")]
	PasskeyNotification = 4,

	/// <summary>The device shows a six-digit passkey for the user to type on this computer.</summary>
	[Description("Passkey")]
	Passkey = 5
}
