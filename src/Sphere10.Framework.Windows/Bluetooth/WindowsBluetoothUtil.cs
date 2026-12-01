// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework;
using Sphere10.Framework.Windows;
using Sphere10.Framework.Windows.Bluetooth;

namespace Tools;

public static partial class Windows {

	/// <summary>
	/// This computer's classic Bluetooth: its radios, the devices they remember, searches for devices in range, the services a device
	/// offers and Windows enables, its COM ports, removing a device and pairing with one. Every call blocks on Windows' Bluetooth stack, so
	/// call it on a worker or use the asynchronous forms.
	/// </summary>
	/// <remarks>Bluetooth Low Energy advertisements, signal strength and GATT need Windows' WinRT API and are not here.</remarks>
	public static partial class Bluetooth {
		/// <summary>How long one unit of a search lasts, as the Bluetooth inquiry counts time.</summary>
		public static readonly TimeSpan InquiryUnit = TimeSpan.FromMilliseconds(1280);

		// How far a device's last-seen time may fall before a search's start and still count as an answer to it.
		private static readonly TimeSpan SeenTolerance = TimeSpan.FromSeconds(2);
		private const int ErrorNoMoreItems = 259;

		/// <summary>Reads every local radio: its name, address, class, maker, versions, supported features and whether other devices can find
		/// it and connect to it. A computer without a radio, or with Bluetooth switched off, has none.</summary>
		public static WindowsBluetoothRadio[] GetRadios() {
			Debug.AssertNotMainThread();
			return WithRadios(radios => radios.Select(radio => radio.Info).ToArray());
		}

		public static Task<WindowsBluetoothRadio[]> GetRadiosAsync(CancellationToken cancellationToken = default) => Task.Run(GetRadios, cancellationToken);

		/// <summary>Creates a data source whose first load reads the radios, as <see cref="GetRadios"/> does.</summary>
		public static WindowsBluetoothRadioDataSource CreateRadioDataSource() => new();

		/// <summary>Reads every device the radios remember, have paired or are connected to. It sends nothing over the air.</summary>
		public static WindowsBluetoothDevice[] GetDevices() {
			Debug.AssertNotMainThread();
			return WithRadios(radios => radios.SelectMany(radio => FindDevices(radio, false, 0)).ToArray());
		}

		public static Task<WindowsBluetoothDevice[]> GetDevicesAsync(CancellationToken cancellationToken = default) => Task.Run(GetDevices, cancellationToken);

		/// <summary>Creates a data source whose first load reads the remembered devices, as <see cref="GetDevices"/> does.</summary>
		public static WindowsBluetoothDeviceDataSource CreateDeviceDataSource() => new();

		/// <summary>Searches for devices in range for about the given time and returns those that answered, remembered or not. The search blocks
		/// for its whole time; Windows counts it in units of <see cref="InquiryUnit"/>, from one to 48.</summary>
		/// <param name="radioAddress">The radio to search with, or null for the first radio.</param>
		/// <param name="duration">How long to search.</param>
		/// <exception cref="InvalidOperationException">There is no radio, or none with that address.</exception>
		public static WindowsBluetoothDevice[] SearchDevices(BluetoothAddress? radioAddress, TimeSpan duration) {
			Debug.AssertNotMainThread();
			Guard.Argument(duration > TimeSpan.Zero, nameof(duration), "A search lasts a positive time.");
			var units = (byte)Math.Clamp(Math.Ceiling(duration / InquiryUnit), 1, WinAPI.BTHPROPS.BLUETOOTH_MAX_INQUIRY_MULTIPLIER);
			return WithRadios(radios => {
				// A remembered device is listed whether or not it answered, so only one the search saw is kept. Windows does not say whether
				// its times are UTC or local, so a time in range either way counts.
				var radio = ChooseRadio(radios, radioAddress);
				var started = DateTime.UtcNow - SeenTolerance;
				var found = FindDevices(radio, true, units);
				var ended = DateTime.UtcNow + SeenTolerance;
				return found.Where(device => !device.IsRemembered || SeenBetween(device.LastSeenUtc, started, ended)).ToArray();
			});
		}

		public static Task<WindowsBluetoothDevice[]> SearchDevicesAsync(BluetoothAddress? radioAddress, TimeSpan duration, CancellationToken cancellationToken = default)
			=> Task.Run(() => SearchDevices(radioAddress, duration), cancellationToken);

		/// <summary>Creates a search that finds devices in rounds for the given time and serves each as it is found. Start it with
		/// <see cref="SteppedDataSourceBase{TResult}.StartAsync"/>.</summary>
		/// <param name="radioAddress">The radio to search with, or null for the first radio.</param>
		/// <param name="searchTime">How long to search.</param>
		public static WindowsBluetoothDiscoveryDataSource CreateDiscoveryDataSource(BluetoothAddress? radioAddress, TimeSpan searchTime) => new(radioAddress, searchTime);

		/// <summary>Removes a device: Windows forgets it and its pairing, and uninstalls its services. Removing a device that is not remembered
		/// fails.</summary>
		public static void RemoveDevice(BluetoothAddress address) {
			Debug.AssertNotMainThread();
			var value = address.Value;
			var error = WinAPI.BTHPROPS.BluetoothRemoveDevice(ref value);
			if (error != 0)
				throw new Win32Exception((int)error);
		}

		public static Task RemoveDeviceAsync(BluetoothAddress address, CancellationToken cancellationToken = default)
			=> Task.Run(() => RemoveDevice(address), cancellationToken);

		// Opens every radio, runs the work and closes the radios.
		private static T WithRadios<T>(Func<IReadOnlyList<OpenRadio>, T> work) {
			// Each radio handle is owned here and closed with CloseHandle.
			var radios = OpenRadios();
			try {
				return work(radios);
			} finally {
				foreach (var radio in radios)
					radio.Handle.Dispose();
			}
		}

		// Opens the local radios and reads what each says about itself.
		private static List<OpenRadio> OpenRadios() {
			// No radio is an empty list, not a failure.
			var radios = new List<OpenRadio>();
			var parameters = new WinAPI.BTHPROPS.BLUETOOTH_FIND_RADIO_PARAMS { dwSize = Marshal.SizeOf<WinAPI.BTHPROPS.BLUETOOTH_FIND_RADIO_PARAMS>() };
			var find = WinAPI.BTHPROPS.BluetoothFindFirstRadio(ref parameters, out var handle);
			if (find == IntPtr.Zero) {
				var error = Marshal.GetLastWin32Error();
				if (error == ErrorNoMoreItems)
					return radios;
				throw new Win32Exception(error);
			}

			// Each radio found is owned before the next is asked for, so a failure leaves nothing open.
			try {
				var more = true;
				while (more) {
					var owned = new SafeFileHandle(handle, true);
					radios.Add(new OpenRadio(owned, ReadRadio(owned)));
					more = WinAPI.BTHPROPS.BluetoothFindNextRadio(find, out handle);
				}
			} catch {
				foreach (var radio in radios)
					radio.Handle.Dispose();
				throw;
			} finally {
				WinAPI.BTHPROPS.BluetoothFindRadioClose(find);
			}
			return radios;
		}

		// Reads a radio's information and, from its driver, its versions and supported features.
		private static WindowsBluetoothRadio ReadRadio(SafeFileHandle radio) {
			// Windows' radio information names the radio.
			var info = new WinAPI.BTHPROPS.BLUETOOTH_RADIO_INFO { dwSize = Marshal.SizeOf<WinAPI.BTHPROPS.BLUETOOTH_RADIO_INFO>() };
			var error = WinAPI.BTHPROPS.BluetoothGetRadioInfo(radio.DangerousGetHandle(), ref info);
			if (error != 0)
				throw new Win32Exception((int)error);

			// The driver's local information adds the versions and the feature mask; a driver that does not answer leaves them unknown.
			var local = new byte[WinAPI.BTHPROPS.BTH_LOCAL_RADIO_INFO_SIZE];
			var known = WinAPI.KERNEL32.DeviceIoControl(radio, WinAPI.BTHPROPS.IOCTL_BTH_GET_LOCAL_INFO, null, 0, local, local.Length, out var returned, IntPtr.Zero)
				&& returned >= local.Length;
			var radioInfo = WinAPI.BTHPROPS.BTH_LOCAL_RADIO_INFO_RADIO_OFFSET;
			byte? lmpVersion = known ? local[radioInfo + 12] : null;
			byte? hciVersion = known ? local[WinAPI.BTHPROPS.BTH_LOCAL_RADIO_INFO_HCI_VERSION_OFFSET] : null;
			ushort? hciRevision = known ? EndianBitConverter.Little.ToUInt16(local, WinAPI.BTHPROPS.BTH_LOCAL_RADIO_INFO_HCI_REVISION_OFFSET) : null;
			BluetoothLmpFeatures? features = known ? (BluetoothLmpFeatures)EndianBitConverter.Little.ToUInt64(local, radioInfo) : null;

			// Whether other devices can find the radio and connect to it is asked of the radio itself.
			var handle = radio.DangerousGetHandle();
			return new WindowsBluetoothRadio(info.szName ?? string.Empty, new BluetoothAddress(info.address), new BluetoothClassOfDevice(info.ulClassofDevice),
				info.manufacturer, lmpVersion, info.lmpSubversion, hciVersion, hciRevision, features, WinAPI.BTHPROPS.BluetoothIsDiscoverable(handle),
				WinAPI.BTHPROPS.BluetoothIsConnectable(handle));
		}

		// The radio with the address, or the first radio when no address is given.
		private static OpenRadio ChooseRadio(IReadOnlyList<OpenRadio> radios, BluetoothAddress? address) {
			// A device or a search needs a radio.
			Guard.Ensure(radios.Count > 0, "This computer has no Bluetooth radio, or Bluetooth is switched off.");
			var radio = address.HasValue ? radios.FirstOrDefault(candidate => candidate.Info.Address == address.Value) : radios[0];
			Guard.Ensure(radio != null, $"This computer has no Bluetooth radio {address}.");
			return radio;
		}

		// Lists the devices a radio knows, and with an inquiry of so many units also those in range that it does not know.
		private static WindowsBluetoothDevice[] FindDevices(OpenRadio radio, bool includeUnknown, byte inquiryUnits) {
			// Remembered, paired and connected devices are always asked for.
			var parameters = new WinAPI.BTHPROPS.BLUETOOTH_DEVICE_SEARCH_PARAMS {
				dwSize = Marshal.SizeOf<WinAPI.BTHPROPS.BLUETOOTH_DEVICE_SEARCH_PARAMS>(),
				fReturnAuthenticated = 1,
				fReturnRemembered = 1,
				fReturnConnected = 1,
				fReturnUnknown = includeUnknown ? 1 : 0,
				fIssueInquiry = inquiryUnits > 0 ? 1 : 0,
				cTimeoutMultiplier = inquiryUnits,
				hRadio = radio.Handle.DangerousGetHandle()
			};
			var info = NewDeviceInfo(default);
			var find = WinAPI.BTHPROPS.BluetoothFindFirstDevice(ref parameters, ref info);
			if (find == IntPtr.Zero) {
				var error = Marshal.GetLastWin32Error();
				if (error == ErrorNoMoreItems)
					return System.Array.Empty<WindowsBluetoothDevice>();
				throw new Win32Exception(error);
			}

			// The search is closed whatever happens while its results are read.
			var devices = new List<WindowsBluetoothDevice>();
			try {
				do {
					devices.Add(ToDevice(info, radio.Info));
					info = NewDeviceInfo(default);
				} while (WinAPI.BTHPROPS.BluetoothFindNextDevice(find, ref info));
			} finally {
				WinAPI.BTHPROPS.BluetoothFindDeviceClose(find);
			}
			return devices.ToArray();
		}

		// A device information structure with its size set, for a device address or none.
		private static WinAPI.BTHPROPS.BLUETOOTH_DEVICE_INFO NewDeviceInfo(BluetoothAddress address)
			=> new() { dwSize = Marshal.SizeOf<WinAPI.BTHPROPS.BLUETOOTH_DEVICE_INFO>(), Address = address.Value, szName = string.Empty };

		// A device as the radio describes it.
		private static WindowsBluetoothDevice ToDevice(WinAPI.BTHPROPS.BLUETOOTH_DEVICE_INFO info, WindowsBluetoothRadio radio)
			=> new(new BluetoothAddress(info.Address), info.szName ?? string.Empty, new BluetoothClassOfDevice(info.ulClassofDevice), info.fConnected != 0,
				info.fRemembered != 0, info.fAuthenticated != 0, info.stLastSeen.ToDateTime(DateTimeKind.Utc), info.stLastUsed.ToDateTime(DateTimeKind.Utc),
				radio.Address, radio.Name);

		// Whether a last-seen time, read as UTC or as local time, falls within the period.
		private static bool SeenBetween(DateTime? seen, DateTime startUtc, DateTime endUtc) {
			// No time means the radio has not seen the device.
			if (!seen.HasValue)
				return false;
			var asLocal = DateTime.SpecifyKind(seen.Value, DateTimeKind.Local).ToUniversalTime();
			return seen.Value >= startUtc && seen.Value <= endUtc || asLocal >= startUtc && asLocal <= endUtc;
		}

		#region Inner Types

		// A radio's owned handle and what it said about itself when it was opened.
		private sealed record OpenRadio(SafeFileHandle Handle, WindowsBluetoothRadio Info);

		#endregion
	}
}
