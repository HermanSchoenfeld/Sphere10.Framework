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
	public static partial class KERNEL32 {

		#region Inner Types

		/// <summary>A date and time as eight 16-bit fields. All zero means no time.</summary>
		/// <remarks>https://learn.microsoft.com/windows/win32/api/minwinbase/ns-minwinbase-systemtime</remarks>
		[StructLayout(LayoutKind.Sequential)]
		public struct SYSTEMTIME {
			public ushort wYear;
			public ushort wMonth;
			public ushort wDayOfWeek;
			public ushort wDay;
			public ushort wHour;
			public ushort wMinute;
			public ushort wSecond;
			public ushort wMilliseconds;

			/// <summary>The time with the given kind, or null when the fields are zero or do not form a date.</summary>
			public DateTime? ToDateTime(DateTimeKind kind) {
				// A year of zero is how Windows says there is no time.
				if (wYear == 0 || wMonth is 0 or > 12 || wDay == 0 || wDay > DateTime.DaysInMonth(wYear, wMonth) || wHour > 23 || wMinute > 59 || wSecond > 59
					|| wMilliseconds > 999)
					return null;
				return new DateTime(wYear, wMonth, wDay, wHour, wMinute, wSecond, wMilliseconds, kind);
			}
		}

		#endregion
	}
}
