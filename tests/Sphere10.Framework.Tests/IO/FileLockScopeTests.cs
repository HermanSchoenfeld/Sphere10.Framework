// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Scopes entered on one lock file take turns, and one that cannot have the lock in time, or ever, says so.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FileLockScopeTests {

	/// <summary>A scope entered while another holds the file waits, and has the lock once the other is disposed.</summary>
	[Test]
	public void ASecondScopeWaitsForTheFirst() {
		// The first scope holds the lock while the second is entered on another thread
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var path = Path.Combine(folder, "test.lock");
		var firstReleased = false;
		bool releasedBeforeSecond;
		using (var first = Tools.Scope.EnterFileLockScope(path, TimeSpan.Zero)) {
			var second = Task.Run(() => {
				using var scope = Tools.Scope.EnterFileLockScope(path, TimeSpan.FromSeconds(10));
				return Volatile.Read(ref firstReleased);
			});
			Thread.Sleep(300);
			Assert.That(second.IsCompleted, Is.False);
			Volatile.Write(ref firstReleased, true);
			first.Dispose();
			releasedBeforeSecond = second.GetAwaiter().GetResult();
		}

		// The second had the lock only after the first let it go, and the file stays for the next scope
		Assert.That(releasedBeforeSecond, Is.True);
		Assert.That(File.Exists(path), Is.True);
	}

	/// <summary>A scope that cannot have the lock within its timeout throws <see cref="TimeoutException"/>.</summary>
	[Test]
	public void AHeldLockTimesOut() {
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var path = Path.Combine(folder, "test.lock");
		using var held = Tools.Scope.EnterFileLockScope(path, TimeSpan.Zero);
		var stopwatch = Stopwatch.StartNew();
		Assert.That(() => Tools.Scope.EnterFileLockScope(path, TimeSpan.FromMilliseconds(200)),
			Throws.TypeOf<TimeoutException>().With.InnerException.InstanceOf<IOException>());
		Assert.That(stopwatch.ElapsedMilliseconds, Is.GreaterThanOrEqualTo(200));
	}

	/// <summary>A lock file in a missing folder fails at once, because waiting would not make the folder.</summary>
	[Test]
	public void AMissingFolderFailsAtOnce() {
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var stopwatch = Stopwatch.StartNew();
		Assert.That(() => Tools.Scope.EnterFileLockScope(Path.Combine(folder, "missing", "test.lock"), TimeSpan.FromSeconds(10)),
			Throws.InstanceOf<DirectoryNotFoundException>());
		Assert.That(stopwatch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)));
	}

	/// <summary>Many scopes entered at once each have the lock alone, so a count kept only inside them never sees two holders.</summary>
	[Test]
	public void OnlyOneScopeHoldsTheLockAtATime() {
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var path = Path.Combine(folder, "test.lock");
		var holders = 0;
		var overlaps = 0;
		Parallel.For(0, 32, _ => {
			using var scope = Tools.Scope.EnterFileLockScope(path, TimeSpan.FromSeconds(30));
			if (Interlocked.Increment(ref holders) > 1)
				Interlocked.Increment(ref overlaps);
			Thread.Sleep(5);
			Interlocked.Decrement(ref holders);
		});
		Assert.That(overlaps, Is.Zero);
	}

	/// <summary>The scope reports the lock file's full path, and a free lock is had at once with a zero timeout.</summary>
	[Test]
	public void AFreeLockIsHadAtOnce() {
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var path = Path.Combine(folder, "test.lock");
		using var scope = Tools.Scope.EnterFileLockScope(path, TimeSpan.Zero);
		Assert.That(scope.Path, Is.EqualTo(Path.GetFullPath(path)));
	}
}
