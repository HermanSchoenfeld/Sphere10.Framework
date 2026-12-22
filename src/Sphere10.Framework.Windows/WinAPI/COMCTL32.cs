// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Runtime.InteropServices;

namespace Sphere10.Framework.Windows;

public static partial class WinAPI {

	public static class COMCTL32 {
		public const uint TCM_ADJUSTRECT = 0x1328;
		public const int TCM_SETCURSEL = 0x130C;
		public const int TCM_SETITEMW = 0x133D;
		public const int TCM_GETITEMW = 0x133C;
		public const int TCM_SETMINTABWIDTH = 0x1331;
		public const uint TCIF_TEXT = 1;
		public const uint TCIF_IMAGE = 2;

		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		public struct TCITEM {
			public uint Mask;
			public uint State;
			public uint StateMask;
			[MarshalAs(UnmanagedType.LPWStr)]
			public string Text;
			public int TextLength;
			public int Image;
			public IntPtr Parameter;
		}


		/// <summary>
		/// Receives dynamic-link library (DLL)-specific version information. 
		/// It is used with the DllGetVersion function
		/// </summary>
		[Serializable]
		[StructLayout(LayoutKind.Sequential)]
		public struct DLLVERSIONINFO {
			/// <summary>
			/// Size of the structure, in bytes. This member must be filled 
			/// in before calling the function
			/// </summary>
			public int cbSize;

			/// <summary>
			/// Major version of the DLL. If the DLL's version is 4.0.950, 
			/// this value will be 4
			/// </summary>
			public int dwMajorVersion;

			/// <summary>
			/// Minor version of the DLL. If the DLL's version is 4.0.950, 
			/// this value will be 0
			/// </summary>
			public int dwMinorVersion;

			/// <summary>
			/// Build number of the DLL. If the DLL's version is 4.0.950, 
			/// this value will be 950
			/// </summary>
			public int dwBuildNumber;

			/// <summary>
			/// Identifies the platform for which the DLL was built
			/// </summary>
			public int dwPlatformID;
		}


		[DllImport("comctl32.dll", SetLastError = true)]
		public static extern int DllGetVersion(ref DLLVERSIONINFO pdvi);

		/// <summary>A window procedure in a window's subclass list. It answers the messages it handles and passes the rest to
		/// <see cref="DefSubclassProc"/>.</summary>
		[UnmanagedFunctionPointer(CallingConvention.Winapi)]
		public delegate IntPtr SubclassProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr referenceData);

		/// <summary>Adds a procedure to a window's subclass list, on the window's own thread. The list's members are removed in any order,
		/// unlike a chain of replaced window procedures, and the common controls (a tool tip, for one) join the same list.</summary>
		[DllImport("comctl32.dll", ExactSpelling = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool SetWindowSubclass(HandleRef window, SubclassProc procedure, UIntPtr id, UIntPtr referenceData);

		/// <summary>Removes the procedure that <see cref="SetWindowSubclass"/> added under the same <paramref name="id"/>.</summary>
		[DllImport("comctl32.dll", ExactSpelling = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool RemoveWindowSubclass(HandleRef window, SubclassProc procedure, UIntPtr id);

		/// <summary>Passes a message from a <see cref="SubclassProc"/> to the next procedure in the window's subclass list, and after the
		/// last one to the window's own procedure.</summary>
		[DllImport("comctl32.dll", ExactSpelling = true)]
		public static extern IntPtr DefSubclassProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

	}

}

