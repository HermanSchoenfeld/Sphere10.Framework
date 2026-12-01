// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Net;

namespace Sphere10.Framework.Windows.Networking;

/// <summary>One address assigned to a network interface, with its subnet mask when it is an IPv4 address.</summary>
/// <param name="Address">The IPv4 or IPv6 address.</param>
/// <param name="IPv4Mask">The subnet mask of an IPv4 address. Null for an IPv6 address and when Windows reports none.</param>
public sealed record WindowsInterfaceAddress(IPAddress Address, IPAddress IPv4Mask);
