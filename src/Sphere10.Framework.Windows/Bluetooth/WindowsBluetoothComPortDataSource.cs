// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>The serial (COM) ports Windows made for Bluetooth serial services, as a data source. They are read once, on the first load,
/// through <c>Tools.Windows.Bluetooth.GetComPorts</c>.</summary>
public sealed class WindowsBluetoothComPortDataSource : ListDataSource<WindowsBluetoothComPort> {
	/// <summary>Creates a source that reads the ports when it is first loaded, sorted by name.</summary>
	public WindowsBluetoothComPortDataSource() => DefaultSortProperty = nameof(WindowsBluetoothComPort.PortName);

	/// <summary>The ports can be read, searched, sorted and paged, and the source notifies when a load has changed them.</summary>
	public override DataSourceCapabilities Capabilities => DataSourceCapabilities.ReadOnly | DataSourceCapabilities.CanNotify;

	/// <summary>Reads the ports.</summary>
	protected override IEnumerable<WindowsBluetoothComPort> Fetch() => Tools.Windows.Bluetooth.GetComPorts();
}
