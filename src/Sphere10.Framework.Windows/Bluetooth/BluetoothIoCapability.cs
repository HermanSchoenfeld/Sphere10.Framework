// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>What a device can show and accept while pairing. The values are Windows' own.</summary>
public enum BluetoothIoCapability : byte {
	/// <summary>A display and no input.</summary>
	[Description("Display Only")]
	DisplayOnly = 0x00,

	/// <summary>A display and yes and no buttons.</summary>
	[Description("Display With Yes/No")]
	DisplayYesNo = 0x01,

	/// <summary>A keyboard and no display.</summary>
	[Description("Keyboard Only")]
	KeyboardOnly = 0x02,

	/// <summary>Neither a display nor input, such as a headset.</summary>
	[Description("No Input Or Output")]
	NoInputNoOutput = 0x03,

	/// <summary>The device did not say.</summary>
	[Description("Undefined")]
	Undefined = 0xff
}
