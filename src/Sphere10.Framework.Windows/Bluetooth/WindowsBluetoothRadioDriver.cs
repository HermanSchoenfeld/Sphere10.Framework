// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>The driver installed for a Bluetooth radio, as Windows' Bluetooth device class records it.</summary>
/// <param name="Description">The device's name in the driver, such as "Intel(R) Wireless Bluetooth(R)".</param>
/// <param name="Provider">Who published the driver.</param>
/// <param name="Version">The driver's version.</param>
/// <param name="Date">The driver's date, or null when it is not recorded.</param>
/// <param name="InfPath">The name of the driver's INF file in Windows' INF folder, such as oem42.inf.</param>
/// <param name="HardwareId">The hardware identifier the driver was installed for, such as USB\VID_8087&amp;PID_0026.</param>
public sealed record WindowsBluetoothRadioDriver(string Description, string Provider, string Version, DateTime? Date, string InfPath, string HardwareId);
