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
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using Microsoft.Win32;
using Sphere10.Framework;
using Sphere10.Framework.Windows;
using Sphere10.Framework.Windows.Printing;

namespace Tools;

public static partial class Windows {

	/// <summary>This computer's printers and print jobs, their commands, the print spooler and its folder. Every call blocks on the spooler or, for a
	/// connected network printer, on its server, so call it on a worker.</summary>
	public static class Printing {
		/// <summary>The print spooler's service.</summary>
		public const string SpoolerServiceName = "Spooler";

		private const int ErrorInsufficientBuffer = 122;

		// The files the spooler keeps for a job: its data, its settings and what it is still writing. Nothing else is ever deleted.
		private static readonly string[] SpoolFileExtensions = { ".spl", ".shd", ".tmp" };

		/// <summary>Reads the printers of this computer and those the user is connected to.</summary>
		/// <exception cref="Win32Exception">The spooler does not run or refuses.</exception>
		public static WindowsPrinter[] GetPrinters() {
			Debug.AssertNotMainThread();
			var defaultName = GetDefaultPrinter();
			return ReadRows<WinAPI.WINSPOOL.PRINTER_INFO_2, WindowsPrinter>((buffer, size) => {
				const uint Scope = WinAPI.WINSPOOL.PRINTER_ENUM_LOCAL | WinAPI.WINSPOOL.PRINTER_ENUM_CONNECTIONS;
				var read = WinAPI.WINSPOOL.EnumPrintersW(Scope, null, 2, buffer, size, out var needed, out var returned);
				return new Reading(read, needed, returned);
			}, row => new WindowsPrinter {
				Name = Text(row.PrinterName), ServerName = Text(row.ServerName), ShareName = Text(row.ShareName), PortName = Text(row.PortName),
				DriverName = Text(row.DriverName), Comment = Text(row.Comment), Location = Text(row.Location), Status = (PrinterStatus)row.Status,
				Attributes = (PrinterAttributes)row.Attributes, JobCount = (int)row.JobCount,
				IsDefault = string.Equals(Text(row.PrinterName), defaultName, StringComparison.OrdinalIgnoreCase)
			});
		}

		/// <summary>Reads the print jobs of one printer in the order they are printed.</summary>
		/// <exception cref="Win32Exception">The printer does not exist, or the spooler does not run or refuses.</exception>
		public static WindowsPrintJob[] GetJobs(string printerName) {
			Debug.AssertNotMainThread();
			Guard.ArgumentNotNullOrWhitespace(printerName, nameof(printerName));
			using var printer = PrinterHandle.Open(printerName);
			return ReadRows<WinAPI.WINSPOOL.JOB_INFO_2, WindowsPrintJob>((buffer, size) => {
				var read = WinAPI.WINSPOOL.EnumJobsW(printer.Value, 0, uint.MaxValue, 2, buffer, size, out var needed, out var returned);
				return new Reading(read, needed, returned);
			}, row => new WindowsPrintJob {
				Id = row.JobId, PrinterName = printerName, Document = Text(row.Document), UserName = Text(row.UserName), MachineName = Text(row.MachineName),
				Status = (PrintJobStatus)row.Status, StatusText = Text(row.StatusText), Position = (int)row.Position, TotalPages = (int)row.TotalPages,
				PagesPrinted = (int)row.PagesPrinted, Size = row.Size, SubmittedUtc = Submitted(row)
			});
		}

		/// <summary>Reads the print jobs of every printer that has any. A printer that is removed meanwhile has none.</summary>
		public static WindowsPrintJob[] GetJobs() {
			var jobs = new List<WindowsPrintJob>();
			foreach (var printer in GetPrinters().Where(printer => printer.JobCount > 0))
				Tools.Exceptions.ExecuteCapturingException<Win32Exception>(() => jobs.AddRange(GetJobs(printer.Name)), out _);
			return jobs.ToArray();
		}

		/// <summary>Creates a data source whose first load reads the printers.</summary>
		public static WindowsPrinterDataSource CreatePrinterDataSource() => new();

		/// <summary>Creates a data source whose first load reads the print jobs of every printer.</summary>
		public static WindowsPrintJobDataSource CreateJobDataSource() => new();

		/// <summary>The user's default printer, or empty when there is none.</summary>
		public static string GetDefaultPrinter() {
			uint size = 0;
			WinAPI.WINSPOOL.GetDefaultPrinterW(null, ref size);
			if (size == 0)
				return string.Empty;
			var name = new char[size];
			return WinAPI.WINSPOOL.GetDefaultPrinterW(name, ref size) ? new string(name, 0, System.Array.IndexOf(name, '\0')) : string.Empty;
		}

		/// <summary>Makes a printer the user's default.</summary>
		public static void SetDefaultPrinter(string printerName) {
			Guard.ArgumentNotNullOrWhitespace(printerName, nameof(printerName));
			if (!WinAPI.WINSPOOL.SetDefaultPrinterW(printerName))
				throw new Win32Exception(Marshal.GetLastWin32Error());
		}

		/// <summary>Pauses or resumes a printer, or deletes all its jobs. It needs the right to manage the printer.</summary>
		public static void ControlPrinter(string printerName, PrinterCommand command) {
			Debug.AssertNotMainThread();
			Guard.ArgumentNotNullOrWhitespace(printerName, nameof(printerName));
			using var printer = PrinterHandle.Open(printerName, WinAPI.WINSPOOL.PRINTER_ACCESS_ADMINISTER);
			var control = command switch {
				PrinterCommand.Pause => WinAPI.WINSPOOL.PRINTER_CONTROL_PAUSE,
				PrinterCommand.Resume => WinAPI.WINSPOOL.PRINTER_CONTROL_RESUME,
				PrinterCommand.CancelAllJobs => WinAPI.WINSPOOL.PRINTER_CONTROL_PURGE,
				_ => throw new ArgumentOutOfRangeException(nameof(command), command, "Choose a supported printer command.")
			};
			if (!WinAPI.WINSPOOL.SetPrinterW(printer.Value, 0, IntPtr.Zero, control))
				throw new Win32Exception(Marshal.GetLastWin32Error());
		}

		/// <summary>Pauses, resumes, restarts or cancels a print job. A user may do it to their own jobs.</summary>
		public static void ControlJob(string printerName, uint jobId, PrintJobCommand command) {
			Debug.AssertNotMainThread();
			Guard.ArgumentNotNullOrWhitespace(printerName, nameof(printerName));
			using var printer = PrinterHandle.Open(printerName);
			var control = command switch {
				PrintJobCommand.Pause => WinAPI.WINSPOOL.JOB_CONTROL_PAUSE,
				PrintJobCommand.Resume => WinAPI.WINSPOOL.JOB_CONTROL_RESUME,
				PrintJobCommand.Restart => WinAPI.WINSPOOL.JOB_CONTROL_RESTART,
				PrintJobCommand.Cancel => WinAPI.WINSPOOL.JOB_CONTROL_DELETE,
				_ => throw new ArgumentOutOfRangeException(nameof(command), command, "Choose a supported print job command.")
			};
			if (!WinAPI.WINSPOOL.SetJobW(printer.Value, jobId, 0, IntPtr.Zero, control))
				throw new Win32Exception(Marshal.GetLastWin32Error());
		}

		/// <summary>The folder where the spooler keeps waiting jobs, as Windows is set up. It is <c>System32\spool\PRINTERS</c> unless it was moved.</summary>
		public static string GetSpoolFolder() {
			var settings = new RegistryAddress(RegistryHive.LocalMachine, RegistryView.Registry64, @"SYSTEM\CurrentControlSet\Control\Print\Printers");
			var configured = Registry.ReadValue(settings, "DefaultSpoolDirectory")?.Data as string;
			return Path.GetFullPath(string.IsNullOrWhiteSpace(configured)
				? Path.Combine(System.Environment.SystemDirectory, "spool", "PRINTERS")
				: System.Environment.ExpandEnvironmentVariables(configured));
		}

		/// <summary>Stops the spooler, deletes the files of every waiting job from its folder and starts it again if it was running. It needs
		/// administrator rights.</summary>
		/// <param name="timeout">How long to wait for the spooler to stop, and again for it to start.</param>
		/// <returns>How many files were deleted.</returns>
		/// <remarks>The spooler is started again also when a file could not be deleted.</remarks>
		public static int ClearSpoolFolder(TimeSpan timeout) {
			Debug.AssertNotMainThread();
			Guard.Argument(timeout > TimeSpan.Zero, nameof(timeout), "The wait must be positive.");

			// A spooler that is stopped stays stopped.
			var running = Services.ReadService(SpoolerServiceName).Status is not (null or ServiceControllerStatus.Stopped);
			if (!running)
				return DeleteSpoolFiles(GetSpoolFolder());

			// A spooler that ran is started again whatever happens, also when it stops only after the wait. One that refused to stop still runs.
			using var restart = Tools.Scope.ExecuteOnDispose(() => {
				if (Services.ReadService(SpoolerServiceName).Status == ServiceControllerStatus.StopPending)
					Services.WaitForStatus(SpoolerServiceName, ServiceControllerStatus.Stopped, timeout);
				if (Services.ReadService(SpoolerServiceName).Status == ServiceControllerStatus.Stopped)
					Services.StartService(SpoolerServiceName, timeout);
			});
			Services.StopService(SpoolerServiceName, timeout);
			return DeleteSpoolFiles(GetSpoolFolder());
		}

		/// <summary>Deletes the spooler's job files from a folder, and nothing else in it or beneath it. The spooler must not be running.</summary>
		/// <returns>How many files were deleted.</returns>
		public static int DeleteSpoolFiles(string folder) {
			Guard.ArgumentNotNullOrWhitespace(folder, nameof(folder));
			Guard.Ensure(Directory.Exists(folder), $"The spool folder '{folder}' does not exist.");
			Guard.Ensure((File.GetAttributes(folder) & FileAttributes.ReparsePoint) == 0, $"The spool folder '{folder}' is a link, and nothing was deleted.");

			// Every file is tried, and the first failure is reported after the rest.
			var deleted = 0;
			Exception failure = null;
			foreach (var file in Directory.GetFiles(folder).Where(file => SpoolFileExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))) {
				Tools.Exceptions.ExecuteCapturingException(() => File.Delete(file), out var error);
				if (error == null)
					deleted++;
				failure ??= error;
			}
			return failure == null ? deleted : throw new IOException($"{deleted:N0} spool files were deleted. {failure.Message}", failure);
		}

		// Reads native rows: once for the size they take, and again while they grow in between.
		private static TRow[] ReadRows<TNative, TRow>(Func<IntPtr, uint, Reading> read, Func<TNative, TRow> convert)
			where TNative : struct {
			uint size = 0;
			while (true) {
				using var buffer = new UnmanagedMemoryScope((int)Math.Max(size, 1));
				var reading = read(size == 0 ? IntPtr.Zero : buffer.Item, size);
				if (!reading.Succeeded) {
					var error = Marshal.GetLastWin32Error();
					if (error != ErrorInsufficientBuffer || reading.Needed <= size)
						throw new Win32Exception(error);
					size = reading.Needed;
					continue;
				}

				// The strings live in the same buffer, so each row is converted before it is released.
				var width = Marshal.SizeOf<TNative>();
				return Enumerable.Range(0, (int)reading.Returned)
					.Select(index => convert(Marshal.PtrToStructure<TNative>(IntPtr.Add(buffer.Item, index * width)))).ToArray();
			}
		}

		private static string Text(IntPtr value) => value == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUni(value) ?? string.Empty;

		// The spooler's time is UTC. A job without one has zeros.
		private static DateTime? Submitted(WinAPI.WINSPOOL.JOB_INFO_2 job) {
			if (job.SubmittedYear == 0 || job.SubmittedMonth is 0 or > 12 || job.SubmittedDay == 0
				|| job.SubmittedDay > DateTime.DaysInMonth(job.SubmittedYear, job.SubmittedMonth))
				return null;
			return new DateTime(job.SubmittedYear, job.SubmittedMonth, job.SubmittedDay, job.SubmittedHour, job.SubmittedMinute, job.SubmittedSecond, DateTimeKind.Utc);
		}

		#region Inner Types

		/// <summary>One call for native rows: whether it worked, the size they take and how many there are.</summary>
		private readonly record struct Reading(bool Succeeded, uint Needed, uint Returned);

		/// <summary>An open printer.</summary>
		private sealed class PrinterHandle : IDisposable {
			private PrinterHandle(IntPtr value) => Value = value;

			/// <summary>The native handle.</summary>
			public IntPtr Value { get; }

			/// <summary>Opens a printer with the rights to print, or with others.</summary>
			public static PrinterHandle Open(string name, uint access = WinAPI.WINSPOOL.PRINTER_ACCESS_USE) {
				var defaults = new WinAPI.WINSPOOL.PRINTER_DEFAULTS { DesiredAccess = access };
				return WinAPI.WINSPOOL.OpenPrinterW(name, out var printer, ref defaults)
					? new PrinterHandle(printer)
					: throw new Win32Exception(Marshal.GetLastWin32Error());
			}

			/// <summary>Closes the printer.</summary>
			public void Dispose() => WinAPI.WINSPOOL.ClosePrinter(Value);
		}

		#endregion
	}
}
