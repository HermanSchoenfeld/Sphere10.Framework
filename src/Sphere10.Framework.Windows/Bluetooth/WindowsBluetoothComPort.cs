// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>A serial (COM) port Windows made for a Bluetooth serial service.</summary>
/// <param name="PortName">The port's name, such as COM5.</param>
/// <param name="IsIncoming">Whether the port waits for devices to connect to this computer. An outgoing port connects to one device.</param>
/// <param name="DeviceAddress">The device an outgoing port connects to, or null for an incoming port.</param>
/// <param name="ServiceClass">The service the port carries, such as the Serial Port profile.</param>
/// <param name="IsPresent">Whether the port exists now; Windows keeps a port it made for a device that is not connected.</param>
public sealed record WindowsBluetoothComPort(string PortName, bool IsIncoming, BluetoothAddress? DeviceAddress, Guid ServiceClass, bool IsPresent);
