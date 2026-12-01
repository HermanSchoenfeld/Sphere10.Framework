// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>A device that answered a search, as <see cref="WindowsBluetoothDiscoveryDataSource"/> found it.</summary>
/// <param name="Device">The device as the radio reported it in the round that first found it.</param>
/// <param name="FoundUtc">When that round ended.</param>
public sealed record WindowsBluetoothDiscoveredDevice(WindowsBluetoothDevice Device, DateTime FoundUtc);
