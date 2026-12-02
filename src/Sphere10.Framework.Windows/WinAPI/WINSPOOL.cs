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

	/// <summary>The print spooler API of winspool.drv: printers, print jobs, their commands and change notifications.</summary>
	/// <remarks>https://learn.microsoft.com/windows/win32/printdocs/printdocs-printing</remarks>
	public static class WINSPOOL {
		private const string Library = "winspool.drv";

		/// <summary>EnumPrinters: the printers installed on this computer.</summary>
		public const uint PRINTER_ENUM_LOCAL = 2;

		/// <summary>EnumPrinters: the network printers the user is connected to.</summary>
		public const uint PRINTER_ENUM_CONNECTIONS = 4;

		/// <summary>The right to administer a printer.</summary>
		public const uint PRINTER_ACCESS_ADMINISTER = 4;

		/// <summary>The right to print.</summary>
		public const uint PRINTER_ACCESS_USE = 8;

		/// <summary>SetPrinter: pause the printer.</summary>
		public const uint PRINTER_CONTROL_PAUSE = 1;

		/// <summary>SetPrinter: resume the paused printer.</summary>
		public const uint PRINTER_CONTROL_RESUME = 2;

		/// <summary>SetPrinter: delete every print job of the printer.</summary>
		public const uint PRINTER_CONTROL_PURGE = 3;

		/// <summary>SetJob: pause the job.</summary>
		public const uint JOB_CONTROL_PAUSE = 1;

		/// <summary>SetJob: resume the paused job.</summary>
		public const uint JOB_CONTROL_RESUME = 2;

		/// <summary>SetJob: print the job from its start again.</summary>
		public const uint JOB_CONTROL_RESTART = 4;

		/// <summary>SetJob: delete the job.</summary>
		public const uint JOB_CONTROL_DELETE = 5;

		/// <summary>A change of a printer's own data, such as its status.</summary>
		public const uint PRINTER_CHANGE_PRINTER = 0x000000FF;

		/// <summary>A print job was added, changed, written to or deleted.</summary>
		public const uint PRINTER_CHANGE_JOB = 0x0000FF00;

		/// <summary>The printers of this computer or of the user. The call is made once for the size and once for the data.</summary>
		[DllImport(Library, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool EnumPrintersW(uint flags, string name, uint level, IntPtr buffer, uint size, out uint needed, out uint returned);

		/// <summary>Opens a printer, or this computer's print server when no name is given.</summary>
		[DllImport(Library, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool OpenPrinterW(string name, out IntPtr printer, ref PRINTER_DEFAULTS defaults);

		/// <summary>Opens a printer, or this computer's print server when no name is given, with the rights to print.</summary>
		[DllImport(Library, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool OpenPrinterW(string name, out IntPtr printer, IntPtr defaults);

		/// <summary>Closes a printer.</summary>
		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool ClosePrinter(IntPtr printer);

		/// <summary>The print jobs of a printer. The call is made once for the size and once for the data.</summary>
		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool EnumJobsW(IntPtr printer, uint firstJob, uint jobCount, uint level, IntPtr buffer, uint size, out uint needed, out uint returned);

		/// <summary>Pauses, resumes or purges a printer.</summary>
		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool SetPrinterW(IntPtr printer, uint level, IntPtr data, uint command);

		/// <summary>Pauses, resumes, restarts or deletes a print job.</summary>
		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool SetJobW(IntPtr printer, uint jobId, uint level, IntPtr data, uint command);

		/// <summary>The user's default printer.</summary>
		[DllImport(Library, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool GetDefaultPrinterW([Out] char[] name, ref uint size);

		/// <summary>Makes a printer the user's default.</summary>
		[DllImport(Library, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool SetDefaultPrinterW(string name);

		/// <summary>A handle that is signalled when a printer or the print server changes.</summary>
		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		public static extern IntPtr FindFirstPrinterChangeNotification(IntPtr printer, uint filter, uint options, IntPtr notifyOptions);

		/// <summary>Reads what changed and rearms the handle.</summary>
		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool FindNextPrinterChangeNotification(IntPtr change, out uint changes, IntPtr options, IntPtr info);

		/// <summary>Closes a change notification.</summary>
		[DllImport(Library, ExactSpelling = true, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool FindClosePrinterChangeNotification(IntPtr change);

		/// <summary>How a printer is opened.</summary>
		[StructLayout(LayoutKind.Sequential)]
		public struct PRINTER_DEFAULTS {
			public IntPtr Datatype;
			public IntPtr DevMode;
			public uint DesiredAccess;
		}

		/// <summary>A printer, as EnumPrinters level 2 reads it.</summary>
		[StructLayout(LayoutKind.Sequential)]
		public struct PRINTER_INFO_2 {
			public IntPtr ServerName;
			public IntPtr PrinterName;
			public IntPtr ShareName;
			public IntPtr PortName;
			public IntPtr DriverName;
			public IntPtr Comment;
			public IntPtr Location;
			public IntPtr DevMode;
			public IntPtr SeparatorFile;
			public IntPtr PrintProcessor;
			public IntPtr Datatype;
			public IntPtr Parameters;
			public IntPtr SecurityDescriptor;
			public uint Attributes;
			public uint Priority;
			public uint DefaultPriority;
			public uint StartTime;
			public uint UntilTime;
			public uint Status;
			public uint JobCount;
			public uint AveragePagesPerMinute;
		}

		/// <summary>A print job, as EnumJobs level 2 reads it.</summary>
		[StructLayout(LayoutKind.Sequential)]
		public struct JOB_INFO_2 {
			public uint JobId;
			public IntPtr PrinterName;
			public IntPtr MachineName;
			public IntPtr UserName;
			public IntPtr Document;
			public IntPtr NotifyName;
			public IntPtr Datatype;
			public IntPtr PrintProcessor;
			public IntPtr Parameters;
			public IntPtr DriverName;
			public IntPtr DevMode;
			public IntPtr StatusText;
			public IntPtr SecurityDescriptor;
			public uint Status;
			public uint Priority;
			public uint Position;
			public uint StartTime;
			public uint UntilTime;
			public uint TotalPages;
			public uint Size;
			public ushort SubmittedYear;
			public ushort SubmittedMonth;
			public ushort SubmittedDayOfWeek;
			public ushort SubmittedDay;
			public ushort SubmittedHour;
			public ushort SubmittedMinute;
			public ushort SubmittedSecond;
			public ushort SubmittedMilliseconds;
			public uint Time;
			public uint PagesPrinted;
		}
	}
}
