// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework.Windows.Networking;

/// <summary>
/// Windows' neighbour table as a data source: the hardware address that answers for each IP address on the local networks, as <c>arp -a</c>
/// lists them for IPv4. The table is read once, on the first load, through <c>Tools.Windows.Network.GetNeighbors</c>. A fresh read is a new
/// source, which <see cref="ActionRefreshableDataSource{TItem}"/> swaps in.
/// </summary>
public sealed class WindowsNetworkNeighborDataSource : ListDataSource<WindowsNetworkNeighbor> {
	/// <summary>Creates a source that reads the table when it is first loaded, sorted by interface name.</summary>
	public WindowsNetworkNeighborDataSource() => DefaultSortProperty = nameof(WindowsNetworkNeighbor.InterfaceName);

	/// <summary>The table can be read, searched, sorted and paged, and the source notifies when a load has changed it.</summary>
	public override DataSourceCapabilities Capabilities => DataSourceCapabilities.ReadOnly | DataSourceCapabilities.CanNotify;

	/// <summary>Reads the table.</summary>
	protected override IEnumerable<WindowsNetworkNeighbor> Fetch() => Tools.Windows.Network.GetNeighbors();
}
