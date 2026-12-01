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
/// Windows' DNS client cache as a data source, the names <c>ipconfig /displaydns</c> lists with each cached record. The cache is read once,
/// on the first load, through <c>Tools.Windows.Network.GetDnsCache</c>. A fresh read is a new source, which
/// <see cref="ActionRefreshableDataSource{TItem}"/> swaps in.
/// </summary>
public sealed class WindowsDnsCacheDataSource : ListDataSource<WindowsDnsCacheEntry> {
	/// <summary>Creates a source that reads the cache when it is first loaded, sorted by name.</summary>
	public WindowsDnsCacheDataSource() => DefaultSortProperty = nameof(WindowsDnsCacheEntry.Name);

	/// <summary>The cache can be read, searched, sorted and paged, and the source notifies when a load has changed it.</summary>
	public override DataSourceCapabilities Capabilities => DataSourceCapabilities.ReadOnly | DataSourceCapabilities.CanNotify;

	/// <summary>Reads the cache.</summary>
	protected override IEnumerable<WindowsDnsCacheEntry> Fetch() => Tools.Windows.Network.GetDnsCache();
}
