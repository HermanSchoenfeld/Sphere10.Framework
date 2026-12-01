// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>The type of an SDP data element, the top five bits of its descriptor byte (Bluetooth Core, Vol 3, Part B, 3.2).</summary>
public enum BluetoothSdpElementType : byte {
	/// <summary>No value.</summary>
	[Description("Nil")]
	Nil = 0,

	/// <summary>An unsigned integer of 1, 2, 4, 8 or 16 bytes.</summary>
	[Description("Unsigned Integer")]
	UnsignedInteger = 1,

	/// <summary>A two's complement integer of 1, 2, 4, 8 or 16 bytes.</summary>
	[Description("Signed Integer")]
	SignedInteger = 2,

	/// <summary>A UUID of 2, 4 or 16 bytes. The short forms stand for the Bluetooth base UUID with that value in its first 32 bits.</summary>
	[Description("UUID")]
	Uuid = 3,

	/// <summary>Text, usually UTF-8.</summary>
	[Description("Text")]
	Text = 4,

	/// <summary>One byte, zero for false.</summary>
	[Description("Boolean")]
	Boolean = 5,

	/// <summary>Elements that all apply.</summary>
	[Description("Sequence")]
	Sequence = 6,

	/// <summary>Elements of which one is chosen.</summary>
	[Description("Alternative")]
	Alternative = 7,

	/// <summary>A URL.</summary>
	[Description("URL")]
	Url = 8
}
