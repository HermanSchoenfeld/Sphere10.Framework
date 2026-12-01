// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Windows;

namespace Sphere10.Framework.UnitTests;

[TestFixture]
[NonParallelizable]
public class WindowsComputerTests {
	[Test]
	public async Task ReadOnlyIdentityProcessorsAndOperatingSystemReturnTypedDetachedData() {
		var identity = await Task.Run(() => Tools.Windows.Computer.Query());
		Assert.That(identity.Name, Is.EqualTo(Environment.MachineName).IgnoreCase);
		Assert.That(identity.TotalPhysicalMemory, Is.GreaterThan(0));
		var processors = await Task.Run(() => Tools.Windows.Computer.GetProcessors());
		Assert.That(processors, Is.Not.Empty);
		Assert.That(processors.All(processor => !string.IsNullOrEmpty(processor.DeviceId)), Is.True);
		var systems = await Task.Run(() => Tools.Windows.Computer.GetOperatingSystems());
		Assert.That(systems, Is.Not.Empty);
		Assert.That(systems.All(system => !string.IsNullOrEmpty(system.Name) && !string.IsNullOrEmpty(system.Version)), Is.True);
		Assert.That(systems.Any(system => string.Equals(system.SystemDirectory, Environment.SystemDirectory, StringComparison.OrdinalIgnoreCase)), Is.True);
		Assert.That(systems.Where(system => system.LastBootUpTime.HasValue).All(system => system.LastBootUpTime.Value.Kind == DateTimeKind.Utc), Is.True);
	}

	[Test]
	public async Task FirmwareAndProductQueriesReturnDetachedArraysWithoutRequiringOptionalHardwareFields() {
		var bios = await Task.Run(() => Tools.Windows.Computer.GetBios());
		var boards = await Task.Run(() => Tools.Windows.Computer.GetBaseboards());
		var products = await Task.Run(() => Tools.Windows.Computer.GetSystemProducts());
		Assert.That(bios, Is.Not.Null);
		Assert.That(boards, Is.Not.Null);
		Assert.That(products, Is.Not.Null);
		Assert.That(bios.All(row => row != null), Is.True);
		Assert.That(boards.All(row => row != null), Is.True);
		Assert.That(products.All(row => row != null), Is.True);
		Assert.That(bios.Where(row => row.ReleaseDate.HasValue).All(row => row.ReleaseDate.Value.Kind == DateTimeKind.Utc), Is.True);
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase("**************.******+***")]
	[TestCase("2026**********.000000+000")]
	[TestCase("not-a-dmtf-date")]
	public void UnknownOrMalformedProviderDatesRemainUnavailableInsteadOfFailingTheInventory(string text) => Assert.That(WindowsComputer.ParseDmtfDate(text), Is.Null);

	[Test]
	public void CompleteProviderDatesAreConvertedToUtc()
		=> Assert.That(WindowsComputer.ParseDmtfDate("20260102030405.000000+000"), Is.EqualTo(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc)));

	[TestCase("identity")]
	[TestCase("products")]
	[TestCase("bios")]
	[TestCase("baseboards")]
	[TestCase("processors")]
	[TestCase("os")]
	public async Task PreCanceledQueriesDoNotStartWindowsProviderCollection(string query) {
		using var cancellation = new CancellationTokenSource();
		cancellation.Cancel();
		var pending = query switch {
			"identity" => (Task)Task.Run(() => Tools.Windows.Computer.Query(cancellation.Token.ThrowIfCancellationRequested), cancellation.Token),
			"products" => Task.Run(() => Tools.Windows.Computer.GetSystemProducts(cancellation.Token.ThrowIfCancellationRequested), cancellation.Token),
			"bios" => Task.Run(() => Tools.Windows.Computer.GetBios(cancellation.Token.ThrowIfCancellationRequested), cancellation.Token),
			"baseboards" => Task.Run(() => Tools.Windows.Computer.GetBaseboards(cancellation.Token.ThrowIfCancellationRequested), cancellation.Token),
			"processors" => Task.Run(() => Tools.Windows.Computer.GetProcessors(cancellation.Token.ThrowIfCancellationRequested), cancellation.Token),
			_ => Task.Run(() => Tools.Windows.Computer.GetOperatingSystems(cancellation.Token.ThrowIfCancellationRequested), cancellation.Token)
		};
		await Assert.ThatAsync(async () => await pending, Throws.InstanceOf<OperationCanceledException>());
	}
}
