// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace Sphere10.Framework.Windows.Networking;

/// <summary>
/// The answer to one DNS lookup as a data source: the records of a name for each of the record types asked for, in the order of the types,
/// as <c>nslookup</c> or <c>Resolve-DnsName</c> would give them. The lookup runs once, on the first load, through
/// <c>Tools.Windows.Network.QueryDns</c>. A name without records of a type adds none, and a name that does not exist gives no rows.
/// </summary>
public sealed class WindowsDnsQueryDataSource : ListDataSource<WindowsDnsRecord> {
	/// <summary>Creates a lookup that runs when the source is first loaded.</summary>
	/// <param name="name">The name to look up, or an IP address for a PTR query.</param>
	/// <param name="types">The record types to ask for, each once, in the order the rows list them.</param>
	/// <param name="server">An IPv4 DNS server to ask instead of the computer's configured servers, or null.</param>
	/// <param name="bypassCache">Whether to skip the DNS client cache and ask the network.</param>
	public WindowsDnsQueryDataSource(string name, WindowsDnsRecordType[] types, IPAddress server = null, bool bypassCache = false) {
		// The inputs never change, so they are checked once and the types are copied.
		Guard.ArgumentNotNullOrWhitespace(name, nameof(name));
		Guard.ArgumentNotNull(types, nameof(types));
		Guard.Argument(types.Length > 0, nameof(types), "Ask for at least one record type.");
		Guard.Argument(server == null || server.AddressFamily == AddressFamily.InterNetwork, nameof(server), "Windows' DnsQuery asks only IPv4 DNS servers.");
		Name = name.Trim();
		Types = types.Distinct().ToArray();
		Server = server;
		BypassCache = bypassCache;
	}

	/// <summary>The name that is looked up.</summary>
	public string Name { get; }

	/// <summary>The record types asked for, in the order the rows list them.</summary>
	public WindowsDnsRecordType[] Types { get; }

	/// <summary>The DNS server asked, or null for the computer's configured servers.</summary>
	public IPAddress Server { get; }

	/// <summary>Whether the DNS client cache is skipped.</summary>
	public bool BypassCache { get; }

	/// <summary>The answer can be read, searched, sorted and paged, and the source notifies when a load has changed it.</summary>
	public override DataSourceCapabilities Capabilities => DataSourceCapabilities.ReadOnly | DataSourceCapabilities.CanNotify;

	/// <summary>Asks for each record type in turn and returns every record found.</summary>
	protected override IEnumerable<WindowsDnsRecord> Fetch() => Types.SelectMany(type => Tools.Windows.Network.QueryDns(Name, type, Server, BypassCache)).ToArray();
}
