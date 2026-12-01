// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;
using System.Net.NetworkInformation;

namespace Sphere10.Framework.Windows.Networking;

/// <summary>
/// One network interface of this computer as <c>Tools.Windows.Network.GetInterfaces</c> and <see cref="WindowsNetworkInterfaceDataSource"/>
/// read it: its identity, state and hardware, and its IP configuration as <c>ipconfig /all</c> shows it.
/// </summary>
/// <remarks>
/// A part Windows would not read is left empty, and the error is kept in <see cref="HardwareError"/> for the hardware and
/// <see cref="AddressError"/> for the IP configuration, so one adapter that cannot be read does not fail the inventory.
/// </remarks>
public sealed class WindowsNetworkInterface {
	/// <summary>Windows' identifier of the interface.</summary>
	public string Id { get; internal set; }

	/// <summary>The interface's name, such as Ethernet or Wi-Fi.</summary>
	public string Name { get; internal set; }

	/// <summary>The adapter's description, usually its hardware name.</summary>
	public string Description { get; internal set; }

	/// <summary>Whether the interface is up, down or in another state.</summary>
	public OperationalStatus Status { get; internal set; }

	/// <summary>What kind of interface it is, such as Ethernet, wireless or loopback.</summary>
	public NetworkInterfaceType InterfaceType { get; internal set; }

	/// <summary>The hardware (MAC) address, empty when the interface has none.</summary>
	public byte[] PhysicalAddress { get; internal set; } = Array.Empty<byte>();

	/// <summary>The link speed Windows reports, in bits per second.</summary>
	public long? LinkSpeedBitsPerSecond { get; internal set; }

	/// <summary>Why the hardware address or the link speed could not be read, or null.</summary>
	public Exception HardwareError { get; internal set; }

	/// <summary>Every address assigned to the interface, IPv4 and IPv6.</summary>
	public IPAddress[] Addresses { get; internal set; } = Array.Empty<IPAddress>();

	/// <summary>Every address assigned to the interface with the subnet mask of each IPv4 address, in the order of <see cref="Addresses"/>.</summary>
	public WindowsInterfaceAddress[] UnicastAddresses { get; internal set; } = Array.Empty<WindowsInterfaceAddress>();

	/// <summary>The default gateways.</summary>
	public IPAddress[] Gateways { get; internal set; } = Array.Empty<IPAddress>();

	/// <summary>The DNS servers the interface uses.</summary>
	public IPAddress[] DnsServers { get; internal set; } = Array.Empty<IPAddress>();

	/// <summary>The DNS suffix of the connection, empty when it has none.</summary>
	public string DnsSuffix { get; internal set; } = string.Empty;

	/// <summary>Whether the interface takes its IPv4 address from DHCP. Null for an interface without IPv4 settings, such as a tunnel.</summary>
	public bool? IsDhcpEnabled { get; internal set; }

	/// <summary>The DHCP servers that gave the interface its address.</summary>
	public IPAddress[] DhcpServers { get; internal set; } = Array.Empty<IPAddress>();

	/// <summary>The IPv4 index of the interface, which DHCP release and renew name it by. Null for an interface without IPv4 settings.</summary>
	public int? IPv4InterfaceIndex { get; internal set; }

	/// <summary>Why the IP configuration could not be read, or null.</summary>
	public Exception AddressError { get; internal set; }
}
