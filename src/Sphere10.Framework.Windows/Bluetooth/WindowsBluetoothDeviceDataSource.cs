// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>The Bluetooth devices this computer remembers, has paired or is connected to, as a data source. They are read once, on the first
/// load, through <c>Tools.Windows.Bluetooth.GetDevices</c>, which sends nothing over the air.</summary>
public sealed class WindowsBluetoothDeviceDataSource : ListDataSource<WindowsBluetoothDevice> {
	/// <summary>Creates a source that reads the devices when it is first loaded, sorted by name.</summary>
	public WindowsBluetoothDeviceDataSource() => DefaultSortProperty = nameof(WindowsBluetoothDevice.Name);

	/// <summary>The devices can be read, searched, sorted and paged, and the source notifies when a load has changed them.</summary>
	public override DataSourceCapabilities Capabilities => DataSourceCapabilities.ReadOnly | DataSourceCapabilities.CanNotify;

	/// <summary>Reads the devices.</summary>
	protected override IEnumerable<WindowsBluetoothDevice> Fetch() => Tools.Windows.Bluetooth.GetDevices();
}
