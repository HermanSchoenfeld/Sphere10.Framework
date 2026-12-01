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

	/// <summary>Winsock's name-space lookups, which Windows' Bluetooth stack answers with a device's service (SDP) records.</summary>
	/// <remarks>https://learn.microsoft.com/windows/win32/bluetooth/bluetooth-and-wsalookupservicebegin-for-service-discovery</remarks>
	public static class WS2_32 {
		private const string Library = "ws2_32.dll";

		/// <summary>The Bluetooth name space.</summary>
		public const int NS_BTH = 16;

		/// <summary>Return each result's blob, which for a Bluetooth service search is the service's SDP record.</summary>
		public const int LUP_RETURN_BLOB = 0x0200;

		/// <summary>Ask the device again instead of answering from Windows' cache of its records.</summary>
		public const int LUP_FLUSHCACHE = 0x1000;

		/// <summary>The buffer was too small; the length was set to the size needed.</summary>
		public const int WSAEFAULT = 10014;

		/// <summary>No more results (WinSock 2).</summary>
		public const int WSA_E_NO_MORE = 10110;

		/// <summary>No more results (WinSock 1).</summary>
		public const int WSAENOMORE = 10102;

		/// <summary>The lookup failed with Winsock's catch-all result; <see cref="WSAGetLastError"/> says why.</summary>
		public const int SOCKET_ERROR = -1;

		/// <summary>The size of WSADATA on this process's pointer width, which only <see cref="WSAStartup"/> writes.</summary>
		public static readonly int WSADATA_SIZE = IntPtr.Size == 8 ? 408 : 400;

		/// <summary>Starts this process's use of Winsock. Calls are counted; each successful one is matched by <see cref="WSACleanup"/>.
		/// Returns a Winsock error code.</summary>
		[DllImport(Library, ExactSpelling = true)]
		public static extern int WSAStartup(ushort version, [Out] byte[] data);

		[DllImport(Library, ExactSpelling = true)]
		public static extern int WSACleanup();

		[DllImport(Library, ExactSpelling = true)]
		public static extern int WSAGetLastError();

		/// <summary>Begins a lookup. For a Bluetooth service search the query's context is the device's address in parentheses and its
		/// service class is the UUID the records must contain. Returns 0 or <see cref="SOCKET_ERROR"/>.</summary>
		[DllImport(Library, ExactSpelling = true)]
		public static extern int WSALookupServiceBeginW(ref WSAQUERYSET restrictions, int controlFlags, out IntPtr lookup);

		/// <summary>Writes the next result, a WSAQUERYSET followed by the data it points to, into the buffer. A buffer too small fails with
		/// <see cref="WSAEFAULT"/> and sets the length needed. Returns 0 or <see cref="SOCKET_ERROR"/>.</summary>
		[DllImport(Library, ExactSpelling = true)]
		public static extern int WSALookupServiceNextW(IntPtr lookup, int controlFlags, ref int bufferLength, IntPtr results);

		[DllImport(Library, ExactSpelling = true)]
		public static extern int WSALookupServiceEnd(IntPtr lookup);

		#region Inner Types

		/// <summary>A lookup's restrictions or one of its results. The pointers belong to whoever filled the structure.</summary>
		[StructLayout(LayoutKind.Sequential)]
		public struct WSAQUERYSET {
			public int dwSize;
			public IntPtr lpszServiceInstanceName;
			public IntPtr lpServiceClassId;
			public IntPtr lpVersion;
			public IntPtr lpszComment;
			public int dwNameSpace;
			public IntPtr lpNSProviderId;
			public IntPtr lpszContext;
			public int dwNumberOfProtocols;
			public IntPtr lpafpProtocols;
			public IntPtr lpszQueryString;
			public int dwNumberOfCsAddrs;
			public IntPtr lpcsaBuffer;
			public int dwOutputFlags;
			public IntPtr lpBlob;
		}

		/// <summary>A counted block of bytes: ULONG cbSize, then the pointer.</summary>
		[StructLayout(LayoutKind.Sequential)]
		public struct BLOB {
			public int cbSize;
			public IntPtr pBlobData;
		}

		#endregion
	}
}
