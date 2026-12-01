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

namespace Sphere10.Framework.Windows.Tests;

/// <summary>Bounded reads of a file range, with and without the revision that the caller inspected earlier.</summary>
[TestFixture, Parallelizable(ParallelScope.Children)]
public class FileRangeTests {
	[Test]
	public async Task ARangeIsReadOnlyFromTheRevisionTheCallerInspected() {
		// A file whose length and write time the caller records, as an inspection would
		var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".bin");
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => File.Delete(path));
		Tools.FileSystem.WriteAllBytes(path, new byte[] { 1, 2, 3, 4 });
		var length = new FileInfo(path).Length;
		var written = File.GetLastWriteTimeUtc(path);
		Assert.That(await Tools.Windows.Files.ReadFileRangeAsync(path, 1, 8, length, written), Is.EqualTo(new byte[] { 2, 3, 4 }),
			"The end of the file bounds the read.");

		// A later write makes the recorded revision stale, while a read that names no revision still succeeds
		using (var file = new FileStream(path, FileMode.Append, FileAccess.Write))
			file.WriteByte(5);
		await Assert.ThatAsync(() => Tools.Windows.Files.ReadFileRangeAsync(path, 1, 8, length, written), Throws.TypeOf<InvalidOperationException>());
		Assert.That(await Tools.Windows.Files.ReadFileRangeAsync(path, 1, 8), Is.EqualTo(new byte[] { 2, 3, 4, 5 }));
	}

	[Test]
	public async Task ACancelledReadFailsAsCancelled() {
		var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".bin");
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => File.Delete(path));
		Tools.FileSystem.WriteAllBytes(path, new byte[] { 1 });
		using var cancellation = new CancellationTokenSource();
		cancellation.Cancel();
		await Assert.ThatAsync(() => Tools.Windows.Files.ReadFileRangeAsync(path, 0, 1, cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
		await Assert.ThatAsync(() => Tools.Windows.Files.ReadFileRangeAsync(path, 0, 1, 1, File.GetLastWriteTimeUtc(path), cancellation.Token),
			Throws.InstanceOf<OperationCanceledException>());
	}
}
