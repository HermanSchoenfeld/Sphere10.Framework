// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Windows.Printing;

namespace Sphere10.Framework.Windows.Tests.Printing;

/// <summary>The printers and jobs of this computer, and the files the spool folder loses. No test prints, changes a printer or stops the spooler.</summary>
[TestFixture]
public class WindowsPrintUtilTests {

	/// <summary>The printers are those Windows lists, and at most one is the default.</summary>
	[Test]
	public async Task PrintersAreThoseOfThisComputer() {
		var printers = await ReadAsync(() => Tools.Windows.Printing.GetPrinters());
		Assert.That(printers.All(printer => printer.Name.Length > 0 && printer.DriverName.Length > 0), Is.True);
		Assert.That(printers.Count(printer => printer.IsDefault), Is.LessThanOrEqualTo(1));

		// Each can be asked for its jobs, which name it.
		foreach (var printer in printers.Where(printer => printer.ServerName.Length == 0)) {
			var jobs = await Task.Run(() => Tools.Windows.Printing.GetJobs(printer.Name));
			Assert.That(jobs.All(job => job.PrinterName == printer.Name), Is.True);
		}
	}

	/// <summary>The data sources serve what the reads return.</summary>
	[Test]
	public async Task TheDataSourcesServeTheReads() {
		var printers = await ReadAsync(() => Tools.Windows.Printing.GetPrinters());
		var served = await Tools.DataSources.ReadAllAsync(Tools.Windows.Printing.CreatePrinterDataSource(), default);
		Assert.That(served.Select(printer => printer.Name), Is.EquivalentTo(printers.Select(printer => printer.Name)));
		Assert.That(async () => await Tools.DataSources.ReadAllAsync(Tools.Windows.Printing.CreateJobDataSource(), default), Throws.Nothing);
	}

	/// <summary>A printer that does not exist is an error for its jobs and its commands.</summary>
	[Test]
	public async Task AMissingPrinterIsAnError() {
		var name = "Missing " + Guid.NewGuid().ToString("N");
		await Assert.ThatAsync(() => Task.Run(() => Tools.Windows.Printing.GetJobs(name)), Throws.InstanceOf<Win32Exception>());
		await Assert.ThatAsync(() => Task.Run(() => Tools.Windows.Printing.ControlPrinter(name, PrinterCommand.Resume)), Throws.InstanceOf<Win32Exception>());
		await Assert.ThatAsync(() => Task.Run(() => Tools.Windows.Printing.ControlJob(name, 1, PrintJobCommand.Resume)), Throws.InstanceOf<Win32Exception>());
	}

	/// <summary>The monitor starts with the spooler and can be disposed at once and again.</summary>
	[Test]
	public async Task TheChangeMonitorStartsAndStops() {
		await ReadAsync(() => Tools.Windows.Printing.GetPrinters());
		var monitor = new WindowsPrinterChangeMonitor();
		monitor.Dispose();
		Assert.That(monitor.Dispose, Throws.Nothing);
	}

	/// <summary>The spool folder is an absolute path.</summary>
	[Test]
	public void TheSpoolFolderIsAnAbsolutePath() => Assert.That(Path.IsPathFullyQualified(Tools.Windows.Printing.GetSpoolFolder()), Is.True);

	/// <summary>Only the spooler's job files are deleted, and only from the folder itself.</summary>
	[Test]
	public void OnlyTheSpoolersFilesAreDeleted() {
		// A folder with job files, another file, and a job file in a folder beneath it.
		var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "spool-" + Guid.NewGuid().ToString("N"))).FullName;
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		foreach (var name in new[] { "00002.SPL", "00002.SHD", "FP00003.spl", "00004.tmp", "keep.txt" })
			File.WriteAllText(Path.Combine(folder, name), name);
		var inner = Directory.CreateDirectory(Path.Combine(folder, "inner")).FullName;
		File.WriteAllText(Path.Combine(inner, "00005.SPL"), "inner");

		// The four job files go and the others stay.
		Assert.That(Tools.Windows.Printing.DeleteSpoolFiles(folder), Is.EqualTo(4));
		Assert.That(Directory.GetFiles(folder).Select(Path.GetFileName), Is.EqualTo(new[] { "keep.txt" }));
		Assert.That(File.Exists(Path.Combine(inner, "00005.SPL")), Is.True);
	}

	/// <summary>A file that cannot be deleted is reported after the others are gone.</summary>
	[Test]
	public void AFileThatCannotBeDeletedIsReportedAfterTheRest() {
		// One of two job files is held open.
		var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "spool-" + Guid.NewGuid().ToString("N"))).FullName;
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		File.WriteAllText(Path.Combine(folder, "00001.SPL"), "free");
		using (new FileStream(Path.Combine(folder, "00000.SPL"), FileMode.Create, FileAccess.Write, FileShare.None)) {
			// The other one is deleted all the same.
			Assert.That(() => Tools.Windows.Printing.DeleteSpoolFiles(folder), Throws.InstanceOf<IOException>().With.Message.Contains("1 spool files were deleted"));
			Assert.That(File.Exists(Path.Combine(folder, "00001.SPL")), Is.False);
		}
	}

	/// <summary>A folder that does not exist is an error.</summary>
	[Test]
	public void AMissingSpoolFolderIsAnError()
		=> Assert.That(() => Tools.Windows.Printing.DeleteSpoolFiles(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))), Throws.InvalidOperationException);

	// Reads on a worker, and skips the test on a computer whose spooler does not run.
	private static async Task<T> ReadAsync<T>(Func<T> read) {
		var result = default(T);
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Win32Exception>(async () => result = await Task.Run(read));
		if (error != null)
			Assert.Ignore("The print spooler does not answer: " + error.Message);
		return result;
	}
}
