// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>One service of a device: what its service record says, and whether Windows has enabled it for this computer.</summary>
/// <param name="ServiceClass">The service's class, the most specific its record names.</param>
/// <param name="Name">The name the record gives the service, or null.</param>
/// <param name="IsEnabled">Whether Windows has enabled the service, so that its driver is installed for the device.</param>
/// <param name="Protocol">The protocol the service is reached over.</param>
/// <param name="Psm">The L2CAP PSM, or null.</param>
/// <param name="Channel">The RFCOMM channel, or null.</param>
/// <param name="Record">The record the device published, or null for a service Windows enabled whose record was not read.</param>
public sealed record WindowsBluetoothService(Guid ServiceClass, string Name, bool IsEnabled, BluetoothServiceProtocol Protocol, ushort? Psm, byte? Channel,
	BluetoothServiceRecord Record);
