// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>The kinds of service a device announces in bits 13 to 23 of its class of device. The values are those bits in place.</summary>
[Flags]
public enum BluetoothServiceClasses : uint {
	/// <summary>No service is announced.</summary>
	None = 0,

	/// <summary>The device is discoverable for a limited time only.</summary>
	[Description("Limited Discoverable Mode")]
	LimitedDiscoverableMode = 1 << 13,

	/// <summary>Low Energy audio.</summary>
	[Description("LE Audio")]
	LowEnergyAudio = 1 << 14,

	/// <summary>Location.</summary>
	[Description("Positioning")]
	Positioning = 1 << 16,

	/// <summary>A LAN or ad hoc network.</summary>
	[Description("Networking")]
	Networking = 1 << 17,

	/// <summary>Printing or speaking.</summary>
	[Description("Rendering")]
	Rendering = 1 << 18,

	/// <summary>Scanning or a microphone.</summary>
	[Description("Capturing")]
	Capturing = 1 << 19,

	/// <summary>Sending and receiving files and objects.</summary>
	[Description("Object Transfer")]
	ObjectTransfer = 1 << 20,

	/// <summary>Speaker, microphone or headset.</summary>
	[Description("Audio")]
	Audio = 1 << 21,

	/// <summary>A phone, modem or headset.</summary>
	[Description("Telephony")]
	Telephony = 1 << 22,

	/// <summary>A web server or WAP.</summary>
	[Description("Information")]
	Information = 1 << 23
}
