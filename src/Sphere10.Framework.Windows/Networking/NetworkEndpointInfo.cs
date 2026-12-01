// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Net.Sockets;
using System.Text.Json.Serialization;
using Sphere10.Framework;
using Sphere10.Framework.Windows.Networking;

namespace Sphere10.Framework.Windows;

/// <summary>One TCP or UDP endpoint of a process, as the native endpoint tables report it.</summary>
public sealed class NetworkEndpointInfo {
	[Browsable(false), JsonIgnore]
	public ProcessIdentity Identity { get; set; }
	[DisplayName("Protocol"), Description("Transport protocol reported by the native endpoint table: TCP or UDP."), ReadOnly(true)]
	public NetworkEndpointProtocol Protocol { get; set; }
	[DisplayName("Address Family"), Description("Internet address family for this endpoint: IPv4 or IPv6."), ReadOnly(true)]
	public NetworkEndpointAddressFamily AddressFamily { get; set; }
	[DisplayName("Local Address"), Description("Local interface address; wildcard addresses indicate bindings to all applicable interfaces."), ReadOnly(true)]
	public string LocalAddress { get; set; } = string.Empty;
	[DisplayName("Local Port"), Description("Local transport port number after conversion from network byte order."), ReadOnly(true)]
	public int? LocalPort { get; set; }
	[DisplayName("Remote Address"), Description("Remote address for an established TCP endpoint; listeners and bound UDP endpoints have none."), ReadOnly(true)]
	public string RemoteAddress { get; set; } = string.Empty;
	[DisplayName("Remote Port"), Description("Remote TCP port number; listeners and bound UDP endpoints have no connected remote port."), ReadOnly(true)]
	public int? RemotePort { get; set; }
	[DisplayName("State"), Description("State reported by Windows for the thread or network endpoint."), ReadOnly(true)]
	public NetworkEndpointState State { get; set; }
	[DisplayName("Process ID (PID)"), Description("Windows identifier for the process. A PID alone is not a permanent identity."), ReadOnly(true)]
	public int? ProcessId { get; set; }
	[DisplayName("Owning Process"), Description("Process name resolved from the endpoint owner PID. The process may exit during collection."), ReadOnly(true)]
	public string ProcessName { get; set; } = string.Empty;
	[DisplayName("Availability Details"), Description("Any failure, access restriction or source limitation affecting this snapshot."), ReadOnly(true)]
	public string Availability { get; set; } = string.Empty;

	/// <summary>A row for an endpoint of the native tables. The caller adds the owning process.</summary>
	public static NetworkEndpointInfo FromEndpoint(WindowsNetworkEndpoint endpoint) {
		Guard.ArgumentNotNull(endpoint, nameof(endpoint));

		// The protocol and family come from the table, and an entry without a TCP state is bound.
		var row = FromTable(endpoint.IsTcp, endpoint.AddressFamily);
		row.LocalAddress = endpoint.LocalAddress.ToString();
		row.LocalPort = endpoint.LocalPort;
		row.RemoteAddress = endpoint.RemoteAddress?.ToString() ?? string.Empty;
		row.RemotePort = endpoint.RemotePort;
		row.State = endpoint.State.HasValue ? Enum.Parse<NetworkEndpointState>(endpoint.State.Value.ToString()) : NetworkEndpointState.Bound;
		return row;
	}

	/// <summary>A row that names only an endpoint table, which a caller uses to report that the table could not be read.</summary>
	public static NetworkEndpointInfo FromTable(bool tcp, AddressFamily family)
		=> new() {
			Protocol = tcp ? NetworkEndpointProtocol.TCP : NetworkEndpointProtocol.UDP,
			AddressFamily = family == System.Net.Sockets.AddressFamily.InterNetwork ? NetworkEndpointAddressFamily.IPv4 : NetworkEndpointAddressFamily.IPv6
		};
}
