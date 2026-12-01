// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>The kind of device a class of device names in its bits 8 to 12. The values are the Bluetooth assigned numbers, so a class
/// outside the list keeps its number.</summary>
public enum BluetoothMajorDeviceClass : byte {
	/// <summary>A device that names no other class.</summary>
	[Description("Miscellaneous")]
	Miscellaneous = 0,

	/// <summary>A desktop, laptop, server or other computer.</summary>
	[Description("Computer")]
	Computer = 1,

	/// <summary>A mobile, cordless or smart phone, or a modem.</summary>
	[Description("Phone")]
	Phone = 2,

	/// <summary>A LAN or network access point.</summary>
	[Description("Network Access Point")]
	NetworkAccessPoint = 3,

	/// <summary>A headset, speaker, headphones, display or other audio or video device.</summary>
	[Description("Audio/Video")]
	AudioVideo = 4,

	/// <summary>A mouse, keyboard, game controller or other input device.</summary>
	[Description("Peripheral")]
	Peripheral = 5,

	/// <summary>A printer, scanner, camera or display.</summary>
	[Description("Imaging")]
	Imaging = 6,

	/// <summary>A watch, glasses or other worn device.</summary>
	[Description("Wearable")]
	Wearable = 7,

	/// <summary>A toy or game.</summary>
	[Description("Toy")]
	Toy = 8,

	/// <summary>A health or fitness device.</summary>
	[Description("Health")]
	Health = 9,

	/// <summary>A device that does not say what it is.</summary>
	[Description("Uncategorized")]
	Uncategorized = 31
}
