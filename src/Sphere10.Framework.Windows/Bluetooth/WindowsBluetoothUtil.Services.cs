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

	public static partial class Bluetooth {
		private const int ErrorMoreData = 234;
		private const ushort WinsockVersion = 0x0202;
		private const int FirstResultBufferBytes = 4096;

		/// <summary>Lists the services Windows has enabled for a device, by their service class.</summary>
		public static Guid[] GetEnabledServices(WindowsBluetoothDevice device) {
			Debug.AssertNotMainThread();
			Guard.ArgumentNotNull(device, nameof(device));
			return WithRadios(radios => {
				// The count is asked for first, and a list that grew meanwhile is asked for again.
				var radio = ChooseRadio(radios, device.RadioAddress);
				var info = NewDeviceInfo(device.Address);
				uint count = 0;
				var error = WinAPI.BTHPROPS.BluetoothEnumerateInstalledServices(radio.Handle.DangerousGetHandle(), ref info, ref count, null);
				while (error == ErrorMoreData) {
					var services = new Guid[count];
					error = WinAPI.BTHPROPS.BluetoothEnumerateInstalledServices(radio.Handle.DangerousGetHandle(), ref info, ref count, services);
					if (error == 0)
						return services.Take((int)count).ToArray();
				}
				if (error != 0)
					throw new Win32Exception((int)error);
				return System.Array.Empty<Guid>();
			});
		}

		/// <summary>Reads the service records a device publishes. Windows answers from what it remembers of a paired device unless
		/// <paramref name="askDevice"/> is set, and asks the device itself otherwise, which needs it in range.</summary>
		/// <exception cref="Win32Exception">The device could not be asked, such as a device out of range whose records Windows does not have.</exception>
		/// <exception cref="System.IO.InvalidDataException">A record the device sent is damaged.</exception>
		public static BluetoothServiceRecord[] GetServiceRecords(BluetoothAddress address, bool askDevice = false) {
			Debug.AssertNotMainThread();

			// Winsock answers the lookup, so the process's use of it is counted for the lookup's time.
			var data = new byte[WinAPI.WS2_32.WSADATA_SIZE];
			var started = WinAPI.WS2_32.WSAStartup(WinsockVersion, data);
			if (started != 0)
				throw new Win32Exception(started);
			try {
				return LookUpServiceRecords(address, askDevice);
			} finally {
				WinAPI.WS2_32.WSACleanup();
			}
		}

		public static Task<BluetoothServiceRecord[]> GetServiceRecordsAsync(BluetoothAddress address, bool askDevice = false,
			CancellationToken cancellationToken = default)
			=> Task.Run(() => GetServiceRecords(address, askDevice), cancellationToken);

		/// <summary>Lists a device's services: each record it publishes, whether Windows has enabled it, and the services Windows enabled whose
		/// record was not read. A device whose records cannot be read still lists the enabled services, and the error says why the rest are missing.</summary>
		/// <param name="device">The device.</param>
		/// <param name="recordsError">Null when the records were read, otherwise why they were not.</param>
		public static WindowsBluetoothService[] GetServices(WindowsBluetoothDevice device, out Exception recordsError) {
			Debug.AssertNotMainThread();
			Guard.ArgumentNotNull(device, nameof(device));

			// The records come from the device or Windows' memory of it, and their failure leaves the enabled services to list.
			var enabled = GetEnabledServices(device);
			BluetoothServiceRecord[] records = null;
			Tools.Exceptions.ExecuteCapturingException(() => records = GetServiceRecords(device.Address), out recordsError);
			records ??= System.Array.Empty<BluetoothServiceRecord>();

			// Each record is one service, enabled when Windows enabled any class it belongs to.
			var services = new List<WindowsBluetoothService>();
			foreach (var record in records) {
				var classes = record.ServiceClasses;
				var protocol = record.RfcommChannel.HasValue
					? BluetoothServiceProtocol.Rfcomm
					: record.L2capPsm.HasValue ? BluetoothServiceProtocol.L2cap : BluetoothServiceProtocol.Unknown;
				services.Add(new WindowsBluetoothService(classes.FirstOrDefault(), record.ServiceName, classes.Any(enabled.Contains), protocol, record.L2capPsm,
					record.RfcommChannel, record));
			}

			// An enabled service no record covers is listed from Windows alone.
			foreach (var service in enabled.Where(service => !services.Any(listed => listed.Record.ServiceClasses.Contains(service))))
				services.Add(new WindowsBluetoothService(service, null, true, BluetoothServiceProtocol.Unknown, null, null, null));
			return services.ToArray();
		}

		/// <summary>Creates a data source whose first load lists a device's services, as <see cref="GetServices"/> does.</summary>
		public static WindowsBluetoothServiceDataSource CreateServiceDataSource(WindowsBluetoothDevice device) => new(device);

		/// <summary>Enables or disables one service of a device: Windows installs or removes the driver that uses it.</summary>
		public static void SetServiceEnabled(WindowsBluetoothDevice device, Guid serviceClass, bool enabled) {
			Debug.AssertNotMainThread();
			Guard.ArgumentNotNull(device, nameof(device));
			WithRadios(radios => {
				// Windows changes the service through the radio that knows the device.
				var radio = ChooseRadio(radios, device.RadioAddress);
				var info = NewDeviceInfo(device.Address);
				var service = serviceClass;
				var flags = enabled ? WinAPI.BTHPROPS.BLUETOOTH_SERVICE_ENABLE : WinAPI.BTHPROPS.BLUETOOTH_SERVICE_DISABLE;
				var error = WinAPI.BTHPROPS.BluetoothSetServiceState(radio.Handle.DangerousGetHandle(), ref info, ref service, flags);
				if (error != 0)
					throw new Win32Exception((int)error);
				return true;
			});
		}

		public static Task SetServiceEnabledAsync(WindowsBluetoothDevice device, Guid serviceClass, bool enabled, CancellationToken cancellationToken = default)
			=> Task.Run(() => SetServiceEnabled(device, serviceClass, enabled), cancellationToken);

		// Asks Winsock's Bluetooth name space for every record that uses L2CAP, which is every record a device publishes.
		private static BluetoothServiceRecord[] LookUpServiceRecords(BluetoothAddress address, bool askDevice) {
			// The device is named by its address in parentheses, and the records by the protocol they share.
			using var context = UnmanagedMemoryScope.FromUnicodeString($"({address})");
			using var serviceClass = new UnmanagedMemoryScope(Marshal.SizeOf<Guid>());
			Marshal.StructureToPtr(BluetoothUuids.L2capProtocol, serviceClass.Item, false);
			var restrictions = new WinAPI.WS2_32.WSAQUERYSET {
				dwSize = Marshal.SizeOf<WinAPI.WS2_32.WSAQUERYSET>(),
				dwNameSpace = WinAPI.WS2_32.NS_BTH,
				lpServiceClassId = serviceClass.Item,
				lpszContext = context.Item
			};
			var flags = WinAPI.WS2_32.LUP_RETURN_BLOB | (askDevice ? WinAPI.WS2_32.LUP_FLUSHCACHE : 0);
			if (WinAPI.WS2_32.WSALookupServiceBeginW(ref restrictions, flags, out var lookup) == WinAPI.WS2_32.SOCKET_ERROR)
				throw new Win32Exception(WinAPI.WS2_32.WSAGetLastError());

			// Each result is a query set whose blob is one record; a result too large for the buffer is asked for again in a larger one.
			var records = new List<BluetoothServiceRecord>();
			var capacity = FirstResultBufferBytes;
			var buffer = Marshal.AllocHGlobal(capacity);
			try {
				while (true) {
					var length = capacity;
					if (WinAPI.WS2_32.WSALookupServiceNextW(lookup, flags, ref length, buffer) == WinAPI.WS2_32.SOCKET_ERROR) {
						var error = WinAPI.WS2_32.WSAGetLastError();
						if (error is WinAPI.WS2_32.WSA_E_NO_MORE or WinAPI.WS2_32.WSAENOMORE)
							break;
						if (error != WinAPI.WS2_32.WSAEFAULT || length <= capacity)
							throw new Win32Exception(error);
						Marshal.FreeHGlobal(buffer);
						buffer = IntPtr.Zero;
						capacity = length;
						buffer = Marshal.AllocHGlobal(capacity);
						continue;
					}
					var result = Marshal.PtrToStructure<WinAPI.WS2_32.WSAQUERYSET>(buffer);
					if (result.lpBlob == IntPtr.Zero)
						continue;
					var blob = Marshal.PtrToStructure<WinAPI.WS2_32.BLOB>(result.lpBlob);
					var bytes = new byte[blob.cbSize];
					Marshal.Copy(blob.pBlobData, bytes, 0, blob.cbSize);
					records.Add(BluetoothServiceRecordSerializer.Instance.DeserializeBytes(bytes, Endianness.BigEndian));
				}
			} finally {
				if (buffer != IntPtr.Zero)
					Marshal.FreeHGlobal(buffer);
				WinAPI.WS2_32.WSALookupServiceEnd(lookup);
			}
			return records.ToArray();
		}
	}
}
