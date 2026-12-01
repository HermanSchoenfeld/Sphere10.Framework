// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>A Bluetooth device as one of this computer's radios knows it: remembered, paired, connected or only found by a search.</summary>
/// <param name="Address">The device's address.</param>
/// <param name="Name">The device's name, empty when the radio has not learned it.</param>
/// <param name="ClassOfDevice">What the device announces about itself.</param>
/// <param name="IsConnected">Whether the device is connected now.</param>
/// <param name="IsRemembered">Whether Windows remembers the device.</param>
/// <param name="IsAuthenticated">Whether the device is paired.</param>
/// <param name="LastSeenUtc">When the radio last saw the device, or null when Windows did not record it.</param>
/// <param name="LastUsedUtc">When the device was last used, or null when Windows did not record it.</param>
/// <param name="RadioAddress">The address of the radio that knows the device.</param>
/// <param name="RadioName">That radio's name.</param>
public sealed record WindowsBluetoothDevice(BluetoothAddress Address, string Name, BluetoothClassOfDevice ClassOfDevice, bool IsConnected, bool IsRemembered,
	bool IsAuthenticated, DateTime? LastSeenUtc, DateTime? LastUsedUtc, BluetoothAddress RadioAddress, string RadioName);
