// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>One device's services as a data source: each record the device publishes and whether Windows enabled it, as
/// <c>Tools.Windows.Bluetooth.GetServices</c> lists them. They are read once, on the first load.</summary>
public sealed class WindowsBluetoothServiceDataSource : ListDataSource<WindowsBluetoothService> {
	/// <summary>Creates a source that reads the device's services when it is first loaded.</summary>
	public WindowsBluetoothServiceDataSource(WindowsBluetoothDevice device) {
		Guard.ArgumentNotNull(device, nameof(device));
		Device = device;
	}

	/// <summary>The device whose services are read.</summary>
	public WindowsBluetoothDevice Device { get; }

	/// <summary>Why the load listed only the services Windows enabled, such as a device out of range whose records Windows does not have;
	/// null when the records were read or before the first load.</summary>
	public Exception RecordsError { get; private set; }

	/// <summary>The services can be read, searched, sorted and paged, and the source notifies when a load has changed them.</summary>
	public override DataSourceCapabilities Capabilities => DataSourceCapabilities.ReadOnly | DataSourceCapabilities.CanNotify;

	/// <summary>Reads the services and remembers why records were missing.</summary>
	protected override IEnumerable<WindowsBluetoothService> Fetch() {
		// The enabled services are listed even when the records are not.
		var services = Tools.Windows.Bluetooth.GetServices(Device, out var recordsError);
		RecordsError = recordsError;
		return services;
	}
}
