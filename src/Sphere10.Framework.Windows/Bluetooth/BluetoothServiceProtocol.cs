// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>The protocol a service is reached over: RFCOMM, which runs over L2CAP and is reached by its channel, or L2CAP alone, reached by
/// its PSM.</summary>
public enum BluetoothServiceProtocol {
	/// <summary>The device's record did not say, or was not read.</summary>
	[Description("Unknown")]
	Unknown = 0,

	/// <summary>L2CAP, reached by its PSM.</summary>
	[Description("L2CAP")]
	L2cap = 1,

	/// <summary>RFCOMM, reached by its channel.</summary>
	[Description("RFCOMM")]
	Rfcomm = 2
}
