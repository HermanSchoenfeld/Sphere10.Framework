// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Runtime.InteropServices;

namespace Sphere10.Framework.Windows;

public static partial class WinAPI {

	/// <summary>
	/// The classic Bluetooth API of bthprops.cpl: radios, remembered and discovered devices, the services Windows enables for a device,
	/// removing a device and pairing with one.
	/// </summary>
	/// <remarks>https://learn.microsoft.com/windows/win32/api/_bluetooth/</remarks>
	public static class BTHPROPS {
		private const string Library = "bthprops.cpl";

		/// <summary>The longest name a radio or device has, in characters.</summary>
		public const int BLUETOOTH_MAX_NAME_SIZE = 248;

		/// <summary>The most a device search's inquiry lasts, in units of 1.28 seconds.</summary>
		public const byte BLUETOOTH_MAX_INQUIRY_MULTIPLIER = 48;

		/// <summary>BluetoothSetServiceState: disable the service.</summary>
		public const uint BLUETOOTH_SERVICE_DISABLE = 0x00;

		/// <summary>BluetoothSetServiceState: enable the service.</summary>
		public const uint BLUETOOTH_SERVICE_ENABLE = 0x01;

		/// <summary>IOCTL_BTH_GET_LOCAL_INFO: CTL_CODE(FILE_DEVICE_BLUETOOTH, 0x00, METHOD_BUFFERED, FILE_ANY_ACCESS), answered with a
		/// BTH_LOCAL_RADIO_INFO.</summary>
		/// <remarks>https://learn.microsoft.com/windows-hardware/drivers/ddi/bthioctl/ni-bthioctl-ioctl_bth_get_local_info</remarks>
		public const uint IOCTL_BTH_GET_LOCAL_INFO = 0x00410000;

		/// <summary>The size of BTH_LOCAL_RADIO_INFO: a 272-byte BTH_DEVICE_INFO, ULONG flags, USHORT hciRevision, UCHAR hciVersion, then the
		/// 13-byte BTH_RADIO_INFO packed straight after it, as bthioctl.h packs its structures to one byte. An Intel AX201 driver returned these
		/// 292 bytes (28 November 2026).</summary>
		public const int BTH_LOCAL_RADIO_INFO_SIZE = 292;

		/// <summary>The offset of hciRevision in BTH_LOCAL_RADIO_INFO.</summary>
		public const int BTH_LOCAL_RADIO_INFO_HCI_REVISION_OFFSET = 276;

		/// <summary>The offset of hciVersion in BTH_LOCAL_RADIO_INFO.</summary>
		public const int BTH_LOCAL_RADIO_INFO_HCI_VERSION_OFFSET = 278;

		/// <summary>The offset of BTH_RADIO_INFO in BTH_LOCAL_RADIO_INFO: ULONGLONG lmpSupportedFeatures, USHORT mfg, USHORT lmpSubversion,
		/// UCHAR lmpVersion, unaligned.</summary>
		public const int BTH_LOCAL_RADIO_INFO_RADIO_OFFSET = 279;

		/// <summary>BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS: the 560-byte BLUETOOTH_DEVICE_INFO, then the method, the device's input and
		/// output capability, the authentication requirements and the number or passkey, each 32 bits.</summary>
		public const int BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS_METHOD_OFFSET = 560;

		/// <summary>The offset of ioCapability in BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS.</summary>
		public const int BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS_IO_CAPABILITY_OFFSET = 564;

		/// <summary>The offset of the Numeric_Value / Passkey union in BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS.</summary>
		public const int BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS_NUMBER_OFFSET = 572;

		/// <summary>BLUETOOTH_AUTHENTICATE_RESPONSE: the device's 64-bit address, the 32-bit method being answered, a 32-byte union of the
		/// PIN (16 bytes, then its length), the numeric comparison value or the passkey (each 32 bits), then the negative response byte,
		/// padded to 48 bytes.</summary>
		public const int BLUETOOTH_AUTHENTICATE_RESPONSE_SIZE = 48;

		/// <summary>The offset of authMethod in BLUETOOTH_AUTHENTICATE_RESPONSE.</summary>
		public const int BLUETOOTH_AUTHENTICATE_RESPONSE_METHOD_OFFSET = 8;

		/// <summary>The offset of the PIN, numeric value or passkey union in BLUETOOTH_AUTHENTICATE_RESPONSE.</summary>
		public const int BLUETOOTH_AUTHENTICATE_RESPONSE_UNION_OFFSET = 12;

		/// <summary>The offset of the PIN's length in BLUETOOTH_AUTHENTICATE_RESPONSE.</summary>
		public const int BLUETOOTH_AUTHENTICATE_RESPONSE_PIN_LENGTH_OFFSET = 28;

		/// <summary>The offset of negativeResponse in BLUETOOTH_AUTHENTICATE_RESPONSE.</summary>
		public const int BLUETOOTH_AUTHENTICATE_RESPONSE_NEGATIVE_OFFSET = 44;

		/// <summary>Begins enumerating the local radios. Returns null and sets ERROR_NO_MORE_ITEMS when there is none. Close each radio
		/// handle with CloseHandle and the search with <see cref="BluetoothFindRadioClose"/>.</summary>
		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		public static extern IntPtr BluetoothFindFirstRadio(ref BLUETOOTH_FIND_RADIO_PARAMS parameters, out IntPtr radio);

		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool BluetoothFindNextRadio(IntPtr find, out IntPtr radio);

		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool BluetoothFindRadioClose(IntPtr find);

		/// <summary>Reads a radio's address, name, class and manufacturer. Returns a Windows error code.</summary>
		[DllImport(Library, ExactSpelling = true)]
		public static extern uint BluetoothGetRadioInfo(IntPtr radio, ref BLUETOOTH_RADIO_INFO info);

		/// <summary>Whether the radio (or any radio, for a null handle) answers inquiries.</summary>
		[DllImport(Library, ExactSpelling = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool BluetoothIsDiscoverable(IntPtr radio);

		/// <summary>Whether the radio (or any radio, for a null handle) accepts incoming connections.</summary>
		[DllImport(Library, ExactSpelling = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool BluetoothIsConnectable(IntPtr radio);

		/// <summary>Begins a device search. With an inquiry it blocks for the inquiry's whole time. Returns null and sets ERROR_NO_MORE_ITEMS
		/// when nothing matches. Close the search with <see cref="BluetoothFindDeviceClose"/>.</summary>
		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		public static extern IntPtr BluetoothFindFirstDevice(ref BLUETOOTH_DEVICE_SEARCH_PARAMS parameters, ref BLUETOOTH_DEVICE_INFO device);

		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool BluetoothFindNextDevice(IntPtr find, ref BLUETOOTH_DEVICE_INFO device);

		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool BluetoothFindDeviceClose(IntPtr find);

		/// <summary>Removes a remembered device and its authentication. Returns a Windows error code.</summary>
		[DllImport(Library, ExactSpelling = true)]
		public static extern uint BluetoothRemoveDevice(ref ulong address);

		/// <summary>Lists the services Windows has enabled for a device. A count too small returns ERROR_MORE_DATA with the count needed.</summary>
		[DllImport(Library, ExactSpelling = true)]
		public static extern uint BluetoothEnumerateInstalledServices(IntPtr radio, ref BLUETOOTH_DEVICE_INFO device, ref uint count, [Out] Guid[] services);

		/// <summary>Enables or disables one service of a device (<see cref="BLUETOOTH_SERVICE_ENABLE"/> or <see cref="BLUETOOTH_SERVICE_DISABLE"/>).
		/// Returns a Windows error code.</summary>
		[DllImport(Library, ExactSpelling = true)]
		public static extern uint BluetoothSetServiceState(IntPtr radio, ref BLUETOOTH_DEVICE_INFO device, ref Guid service, uint flags);

		/// <summary>Pairs with a device. With a callback registered through <see cref="BluetoothRegisterForAuthenticationEx"/> Windows asks
		/// the callback instead of showing its own wizard, and blocks until the pairing ends. Returns a Windows error code.</summary>
		[DllImport(Library, ExactSpelling = true)]
		public static extern uint BluetoothAuthenticateDeviceEx(IntPtr parentWindow, IntPtr radio, ref BLUETOOTH_DEVICE_INFO device, IntPtr outOfBandData,
			AUTHENTICATION_REQUIREMENTS requirements);

		/// <summary>Registers the callback that answers a device's pairing requests. Unregister it with <see cref="BluetoothUnregisterAuthentication"/>,
		/// keeping the delegate alive until then. Returns a Windows error code.</summary>
		[DllImport(Library, ExactSpelling = true)]
		public static extern uint BluetoothRegisterForAuthenticationEx(ref BLUETOOTH_DEVICE_INFO device, out IntPtr registration, PFN_AUTHENTICATION_CALLBACK_EX callback,
			IntPtr parameter);

		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool BluetoothUnregisterAuthentication(IntPtr registration);

		/// <summary>Answers a pairing request the callback received with a BLUETOOTH_AUTHENTICATE_RESPONSE laid out as the offsets above say.
		/// Returns a Windows error code.</summary>
		[DllImport(Library, ExactSpelling = true)]
		public static extern uint BluetoothSendAuthenticationResponseEx(IntPtr radio, [In] byte[] response);

		#region Inner Types

		/// <summary>Called on a Windows thread when a device asks to pair. <paramref name="callbackParameters"/> points to a
		/// BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS; see its offsets above.</summary>
		[UnmanagedFunctionPointer(CallingConvention.Winapi)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public delegate bool PFN_AUTHENTICATION_CALLBACK_EX(IntPtr parameter, IntPtr callbackParameters);

		/// <summary>How a pairing is confirmed.</summary>
		public enum BLUETOOTH_AUTHENTICATION_METHOD {
			BLUETOOTH_AUTHENTICATION_METHOD_LEGACY = 0x1,
			BLUETOOTH_AUTHENTICATION_METHOD_OOB = 0x2,
			BLUETOOTH_AUTHENTICATION_METHOD_NUMERIC_COMPARISON = 0x3,
			BLUETOOTH_AUTHENTICATION_METHOD_PASSKEY_NOTIFICATION = 0x4,
			BLUETOOTH_AUTHENTICATION_METHOD_PASSKEY = 0x5
		}

		/// <summary>What a device can show and accept during pairing.</summary>
		public enum BLUETOOTH_IO_CAPABILITY {
			BLUETOOTH_IO_CAPABILITY_DISPLAYONLY = 0x00,
			BLUETOOTH_IO_CAPABILITY_DISPLAYYESNO = 0x01,
			BLUETOOTH_IO_CAPABILITY_KEYBOARDONLY = 0x02,
			BLUETOOTH_IO_CAPABILITY_NOINPUTNOOUTPUT = 0x03,
			BLUETOOTH_IO_CAPABILITY_UNDEFINED = 0xff
		}

		/// <summary>The protection a pairing asks for.</summary>
		public enum AUTHENTICATION_REQUIREMENTS {
			MITMProtectionNotRequired = 0x00,
			MITMProtectionRequired = 0x01,
			MITMProtectionNotRequiredBonding = 0x02,
			MITMProtectionRequiredBonding = 0x03,
			MITMProtectionNotRequiredGeneralBonding = 0x04,
			MITMProtectionRequiredGeneralBonding = 0x05,
			MITMProtectionNotDefined = 0xff
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct BLUETOOTH_FIND_RADIO_PARAMS {
			public int dwSize;
		}

		/// <summary>520 bytes: dwSize, the 8-aligned address, the name, the class of device, the LMP subversion and the manufacturer.</summary>
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		public struct BLUETOOTH_RADIO_INFO {
			public int dwSize;
			public ulong address;
			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = BLUETOOTH_MAX_NAME_SIZE)]
			public string szName;
			public uint ulClassofDevice;
			public ushort lmpSubversion;
			public ushort manufacturer;
		}

		/// <summary>Which devices a search returns, whether it inquires and for how long (in units of 1.28 seconds), and on which radio
		/// (null for every radio).</summary>
		[StructLayout(LayoutKind.Sequential)]
		public struct BLUETOOTH_DEVICE_SEARCH_PARAMS {
			public int dwSize;
			public int fReturnAuthenticated;
			public int fReturnRemembered;
			public int fReturnUnknown;
			public int fReturnConnected;
			public int fIssueInquiry;
			public byte cTimeoutMultiplier;
			public IntPtr hRadio;
		}

		/// <summary>560 bytes: dwSize, the 8-aligned address, the class of device, three BOOL flags, the last-seen and last-used times and the name.</summary>
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		public struct BLUETOOTH_DEVICE_INFO {
			public int dwSize;
			public ulong Address;
			public uint ulClassofDevice;
			public int fConnected;
			public int fRemembered;
			public int fAuthenticated;
			public KERNEL32.SYSTEMTIME stLastSeen;
			public KERNEL32.SYSTEMTIME stLastUsed;
			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = BLUETOOTH_MAX_NAME_SIZE)]
			public string szName;
		}

		#endregion
	}
}
