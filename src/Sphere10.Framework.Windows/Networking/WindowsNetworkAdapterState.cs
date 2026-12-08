// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Networking;

/// <summary>One adapter as Network Connections lists it, and whether it is enabled.</summary>
/// <param name="Id">The interface GUID in braces, as <see cref="WindowsNetworkInterface.Id"/> reports it.</param>
/// <param name="Name">The connection name, such as "Ethernet" or "WiFi".</param>
/// <param name="Description">The adapter's device name.</param>
/// <param name="Enabled">Whether the adapter is enabled; a disabled adapter has no interface until it is enabled again.</param>
public sealed record WindowsNetworkAdapterState(string Id, string Name, string Description, bool Enabled, bool IsHardwareInterface);
