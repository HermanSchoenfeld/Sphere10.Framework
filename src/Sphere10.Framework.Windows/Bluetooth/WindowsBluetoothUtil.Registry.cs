// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using Sphere10.Framework;
using Sphere10.Framework.Windows.Bluetooth;

namespace Tools;

public static partial class Windows {

	public static partial class Bluetooth {
		// Windows' Bluetooth device class, whose driver keys describe the radio and Windows' own Bluetooth enumerators.
		private const string BluetoothClassKey = @"SYSTEM\CurrentControlSet\Control\Class\{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}";

		// The devices Windows' Bluetooth bus driver made for remote services, among them the serial ports.
		private const string BluetoothEnumKey = @"SYSTEM\CurrentControlSet\Enum\BTHENUM";

		// The serial ports that exist now, one value per port.
		private const string SerialPortsKey = @"HARDWARE\DEVICEMAP\SERIALCOMM";

		/// <summary>Lists the serial (COM) ports Windows made for Bluetooth serial services, present or not, as Device Manager records them.</summary>
		public static WindowsBluetoothComPort[] GetComPorts() {
			Debug.AssertNotMainThread();

			// The ports that exist now are the values of the serial port map.
			using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
			using var serialPorts = machine.OpenSubKey(SerialPortsKey);
			var present = new HashSet<string>(serialPorts?.GetValueNames().Select(name => serialPorts.GetValue(name) as string).Where(port => port != null)
				?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);

			// Each service key is named by its class, and each of its instances by the device's address after the last ampersand.
			using var enumerated = machine.OpenSubKey(BluetoothEnumKey);
			if (enumerated == null)
				return System.Array.Empty<WindowsBluetoothComPort>();
			var ports = new List<WindowsBluetoothComPort>();
			foreach (var serviceName in enumerated.GetSubKeyNames()) {
				if (!TryReadServiceClass(serviceName, out var serviceClass))
					continue;
				using var service = enumerated.OpenSubKey(serviceName);
				foreach (var instanceName in service?.GetSubKeyNames() ?? System.Array.Empty<string>()) {
					using var parameters = service.OpenSubKey(instanceName + @"\Device Parameters");
					if (parameters?.GetValue("PortName") is not string portName || string.IsNullOrWhiteSpace(portName))
						continue;
					var address = ReadInstanceAddress(instanceName);
					ports.Add(new WindowsBluetoothComPort(portName, address == null, address, serviceClass, present.Contains(portName)));
				}
			}
			return ports.OrderBy(port => port.PortName, StringComparer.OrdinalIgnoreCase).ToArray();
		}

		public static Task<WindowsBluetoothComPort[]> GetComPortsAsync(CancellationToken cancellationToken = default) => Task.Run(GetComPorts, cancellationToken);

		/// <summary>Creates a data source whose first load lists the Bluetooth COM ports, as <see cref="GetComPorts"/> does.</summary>
		public static WindowsBluetoothComPortDataSource CreateComPortDataSource() => new();

		/// <summary>Reads the drivers installed for this computer's Bluetooth radios. Windows' own Bluetooth enumerators and protocol drivers, in
		/// the same device class, are left out.</summary>
		public static WindowsBluetoothRadioDriver[] GetRadioDrivers() {
			Debug.AssertNotMainThread();

			// The radio's driver is the one installed for a hardware bus, not for Windows' Bluetooth bus (BTH\...).
			using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
			using var drivers = machine.OpenSubKey(BluetoothClassKey);
			var radios = new List<WindowsBluetoothRadioDriver>();
			foreach (var name in drivers?.GetSubKeyNames() ?? System.Array.Empty<string>()) {
				// A key Windows does not let this account read, such as Properties, is not a driver.
				RegistryKey driver = null;
				Tools.Exceptions.ExecuteCapturingException(() => driver = drivers.OpenSubKey(name), out _);
				using (driver) {
					if (driver?.GetValue("MatchingDeviceId") is not string hardwareId || hardwareId.StartsWith("BTH", StringComparison.OrdinalIgnoreCase))
						continue;
					radios.Add(new WindowsBluetoothRadioDriver(driver.GetValue("DriverDesc") as string, driver.GetValue("ProviderName") as string,
						driver.GetValue("DriverVersion") as string, ReadDriverDate(driver), driver.GetValue("InfPath") as string, hardwareId));
				}
			}
			return radios.ToArray();
		}

		public static Task<WindowsBluetoothRadioDriver[]> GetRadioDriversAsync(CancellationToken cancellationToken = default)
			=> Task.Run(GetRadioDrivers, cancellationToken);

		// The driver's date, which Windows records as month-day-year, or null when it is missing.
		private static DateTime? ReadDriverDate(RegistryKey driver)
			=> DateTime.TryParseExact(driver.GetValue("DriverDate") as string, "M-d-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

		/// <summary>Reads the service class from a BTHENUM key's name, which starts with the class in braces, such as
		/// {00001101-0000-1000-8000-00805f9b34fb}_LOCALMFG&amp;0002.</summary>
		internal static bool TryReadServiceClass(string keyName, out Guid serviceClass) {
			// The class is the braced part before the first underscore.
			serviceClass = Guid.Empty;
			var end = keyName.IndexOf('}');
			return keyName.StartsWith("{") && end > 0 && Guid.TryParse(keyName[..(end + 1)], out serviceClass);
		}

		/// <summary>Reads the device address from a BTHENUM instance's name, such as 7&amp;1a2b3c4d&amp;0&amp;98D331F41B22_C00000000. An address of
		/// zeros, which an incoming port has, is null.</summary>
		internal static BluetoothAddress? ReadInstanceAddress(string instanceName) {
			// The address is the part after the last ampersand, up to the underscore.
			var start = instanceName.LastIndexOf('&') + 1;
			var end = instanceName.IndexOf('_', start);
			var text = end < 0 ? instanceName[start..] : instanceName[start..end];
			return BluetoothAddress.TryParse(text, out var address) && !address.IsEmpty ? address : null;
		}
	}
}
