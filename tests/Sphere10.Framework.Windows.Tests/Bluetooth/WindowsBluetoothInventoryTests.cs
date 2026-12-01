// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Windows.Bluetooth;

namespace Sphere10.Framework.Windows.Tests;

/// <summary>This computer's radios, remembered devices, radio driver and Bluetooth COM ports, read without sending anything over the air.
/// A computer without a radio switched on skips the radio checks.</summary>
[TestFixture]
public class WindowsBluetoothInventoryTests {
	[Test]
	[Category("Integration")]
	public async Task TheInventoriesAreReadOnTheirFirstLoadWithoutSendingAnything() {
		// Each source reads once, when it is first loaded
		var radioSource = Tools.Windows.Bluetooth.CreateRadioDataSource();
		Assert.That(radioSource.RequiresLoad, Is.True);
		var radios = await Tools.DataSources.ReadAllAsync(radioSource);
		var devices = await Tools.DataSources.CaptureAsync<WindowsBluetoothDevice>(() => Tools.Windows.Bluetooth.CreateDeviceDataSource());
		var ports = await Tools.DataSources.CaptureAsync<WindowsBluetoothComPort>(() => Tools.Windows.Bluetooth.CreateComPortDataSource());
		var drivers = await Task.Run(Tools.Windows.Bluetooth.GetRadioDrivers);
		foreach (var radio in radios) {
			TestContext.Out.WriteLine($"Radio {radio.Name} {radio.Address} class {radio.ClassOfDevice.Value:X6} maker {radio.ManufacturerId}");
			TestContext.Out.WriteLine($"  LMP {radio.LmpVersion}.{radio.LmpSubversion} HCI {radio.HciVersion}.{radio.HciRevision} features {(ulong?)radio.Features:X16}");
			TestContext.Out.WriteLine($"  discoverable {radio.IsDiscoverable} connectable {radio.IsConnectable}");
		}
		foreach (var device in devices)
			TestContext.Out.WriteLine($"Device {device.Address} '{device.Name}' class {device.ClassOfDevice.Value:X6} seen {device.LastSeenUtc:o}");
		foreach (var driver in drivers)
			TestContext.Out.WriteLine($"Driver {driver.Description} {driver.Provider} {driver.Version} {driver.Date:d} {driver.InfPath} {driver.HardwareId}");
		TestContext.Out.WriteLine($"{ports.Length} COM ports");

		// A radio has an address and a name, its devices name it, and a driver is installed for it
		if (radios.Length == 0)
			Assert.Ignore("This computer has no Bluetooth radio switched on.");
		Assert.That(radios.Select(radio => radio.Address.IsEmpty), Is.All.False);
		Assert.That(devices.Select(device => device.RadioAddress), Is.SubsetOf(radios.Select(radio => radio.Address)));
		Assert.That(drivers, Is.Not.Empty);
		Assert.That(drivers.Select(driver => driver.HardwareId), Has.None.StartsWith("BTH"), "Windows' own Bluetooth enumerators are not radios.");

		// The feature mask of a driver that reports one is read where Windows puts it
		foreach (var radio in radios.Where(radio => radio.LmpVersion.HasValue))
			Assert.That(radio.Features.Value.HasFlag(BluetoothLmpFeatures.ExtendedFeatures) || radio.LmpVersion < 3, Is.True,
				"Every controller since Bluetooth 2.0 has extended features, so a mask without them was read at the wrong place.");
	}
}
