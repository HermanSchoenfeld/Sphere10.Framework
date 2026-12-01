// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>This computer's Bluetooth radios as a data source. They are read once, on the first load, through
/// <c>Tools.Windows.Bluetooth.GetRadios</c>; a fresh read is a new source, which <see cref="ActionRefreshableDataSource{TItem}"/> swaps in.</summary>
public sealed class WindowsBluetoothRadioDataSource : ListDataSource<WindowsBluetoothRadio> {
	/// <summary>Creates a source that reads the radios when it is first loaded, sorted by name.</summary>
	public WindowsBluetoothRadioDataSource() => DefaultSortProperty = nameof(WindowsBluetoothRadio.Name);

	/// <summary>The radios can be read, searched, sorted and paged, and the source notifies when a load has changed them.</summary>
	public override DataSourceCapabilities Capabilities => DataSourceCapabilities.ReadOnly | DataSourceCapabilities.CanNotify;

	/// <summary>Reads the radios.</summary>
	protected override IEnumerable<WindowsBluetoothRadio> Fetch() => Tools.Windows.Bluetooth.GetRadios();
}
