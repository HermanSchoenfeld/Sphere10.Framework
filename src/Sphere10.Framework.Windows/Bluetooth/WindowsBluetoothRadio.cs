// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>One of this computer's Bluetooth radios, as Windows and its driver describe it.</summary>
/// <param name="Name">The name other devices see.</param>
/// <param name="Address">The radio's own address.</param>
/// <param name="ClassOfDevice">The class this computer announces through the radio.</param>
/// <param name="ManufacturerId">The Bluetooth company identifier of the radio's maker.</param>
/// <param name="LmpVersion">The Bluetooth version the controller implements as its LMP version number (12 is Bluetooth 5.3), or null when
/// the driver did not say.</param>
/// <param name="LmpSubversion">The maker's own version of the controller's firmware.</param>
/// <param name="HciVersion">The HCI version number, or null when the driver did not say.</param>
/// <param name="HciRevision">The HCI revision, or null when the driver did not say.</param>
/// <param name="Features">What the controller supports, or null when the driver did not say.</param>
/// <param name="IsDiscoverable">Whether the radio answers other devices' searches.</param>
/// <param name="IsConnectable">Whether the radio accepts connections other devices start.</param>
public sealed record WindowsBluetoothRadio(string Name, BluetoothAddress Address, BluetoothClassOfDevice ClassOfDevice, ushort ManufacturerId, byte? LmpVersion,
	ushort LmpSubversion, byte? HciVersion, ushort? HciRevision, BluetoothLmpFeatures? Features, bool IsDiscoverable, bool IsConnectable);
