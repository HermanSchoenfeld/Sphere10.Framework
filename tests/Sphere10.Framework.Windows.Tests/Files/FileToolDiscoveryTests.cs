// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Windows.Files;

namespace Sphere10.Framework.Windows.Tests;

[TestFixture, Parallelizable(ParallelScope.Children)]
public class FileToolDiscoveryTests {
	[Test]
	public async Task TheFactoryReturnsFreshInspectionServicesAndACancelledRequestNeverStarts() {
		var inspection = Tools.Windows.Files.CreateInspectionService();
		Assert.That(inspection, Is.Not.SameAs(Tools.Windows.Files.CreateInspectionService()));
		using var cancellation = new CancellationTokenSource();
		cancellation.Cancel();
		await Assert.ThatAsync(async () => await Task.Run(() =>
			inspection.Inspect(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")), cancellation.Token.ThrowIfCancellationRequested), cancellation.Token),
			Throws.InstanceOf<OperationCanceledException>());
	}
}
