// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>One attribute of a service record: its identifier and its value.</summary>
/// <param name="Id">The attribute's identifier, such as 0x0001 for the service class list.</param>
/// <param name="Value">The attribute's value.</param>
public sealed record BluetoothSdpAttribute(ushort Id, BluetoothSdpElement Value);
