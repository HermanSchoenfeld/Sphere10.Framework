// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Sphere10.Framework.NUnit;

namespace Sphere10.Framework.Tests;

/// <summary>Tests an <see cref="EncryptedTransactionalList{T}"/> as a list, through commits, rollbacks and reopening.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class EncryptedTransactionalListTests {

	/// <summary>Items committed to a list read back when it is reopened with its key.</summary>
	[Test]
	public void ReopensWithWhatWasCommitted([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		// One item is committed and another left uncommitted
		using var files = new TestFiles();
		var key = StreamEncryptionKey.Generate(1);
		using (var list = files.Open(key, policy)) {
			list.Load();
			list.Add("Hello World!");
			list.Commit();
			list.Add("uncommitted");
		}

		// The file reopens with the committed item and leaves no page behind
		Assert.That(Tools.FileSystem.CountDirectoryContents(files.Folder), Is.EqualTo(0));
		using var reopened = files.Open(key, policy, FileAccessMode.OpenOrCreate);
		Assert.That(reopened.RequiresLoad, Is.True);
		reopened.Load();
		Assert.That(reopened, Is.EqualTo(new[] { "Hello World!" }));
	}

	/// <summary>A list passes the list integration suite and commits what it ends with.</summary>
	[Test]
	public void IntegrationTests_Commit([Values(0, 1, 50)] int maxCapacity, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		// The suite's random changes are committed and compared after reopening
		using var files = new TestFiles();
		var key = StreamEncryptionKey.Generate(1);
		string[] committed;
		using (var list = files.Open(key, policy)) {
			list.Load();
			AssertEx.ListIntegrationTest(list, maxCapacity, (rng, i) => Tools.Array.Gen(i, rng.NextString(0, 100)));
			list.Commit();
			committed = list.ToArray();
		}
		using var reopened = files.Open(key, policy);
		Assert.That(reopened, Is.EqualTo(committed));
	}

	/// <summary>A list passes the list integration suite and rolls back to empty.</summary>
	[Test]
	public void IntegrationTests_Rollback([Values(0, 1, 50)] int maxCapacity, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		using var files = new TestFiles();
		using var list = files.Open(StreamEncryptionKey.Generate(1), policy);
		list.Load();
		AssertEx.ListIntegrationTest(list, maxCapacity, (rng, i) => Tools.Array.Gen(i, rng.NextString(0, 100)));
		list.Rollback();
		Assert.That(list.Count, Is.EqualTo(0));
	}

	/// <summary>Rolling back returns to the last commit, and the list keeps working after it.</summary>
	[Test]
	public void RollbackReturnsToTheLastCommit([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		// Changes after a commit are rolled back, and a later commit is kept
		using var files = new TestFiles();
		var key = StreamEncryptionKey.Generate(1);
		using (var list = files.Open(key, policy)) {
			list.AddRange(new[] { "one", "two" });
			list.Commit();
			list.Update(0, "first");
			list.Add("three");
			list.Rollback();
			Assert.That(list, Is.EqualTo(new[] { "one", "two" }));
			list.Add("four");
			list.Commit();
		}
		using var reopened = files.Open(key, policy);
		Assert.That(reopened, Is.EqualTo(new[] { "one", "two", "four" }));
	}

	/// <summary>Rolling back a new file before its first commit keeps its header, so the file still opens with its key.</summary>
	[Test]
	public void ANewFileRolledBackKeepsItsHeader() {
		// The first changes to a new file are rolled back and the next ones committed
		using var files = new TestFiles();
		var key = StreamEncryptionKey.Generate(1);
		using (var list = files.Open(key, ClusteredStreamsPolicy.Default)) {
			list.Add("rolled back");
			list.Rollback();
			Assert.That(list.Count, Is.EqualTo(0));
			list.Add("kept");
			list.Commit();
		}
		using var reopened = files.Open(key, ClusteredStreamsPolicy.Default);
		Assert.That(reopened, Is.EqualTo(new[] { "kept" }));
	}

	/// <summary>A list on a file opened for reading refuses changes, and a writable one accepts them.</summary>
	[Test]
	public void FileOpenedForReadingRefusesChanges([Values] bool readOnly) {
		// Two items are committed and the file reopened in the access mode under test
		using var files = new TestFiles();
		var key = StreamEncryptionKey.Generate(1);
		using (var stored = files.Open(key, ClusteredStreamsPolicy.Default)) {
			stored.AddRange(new[] { "one", "two" });
			stored.Commit();
		}
		var accessMode = readOnly ? FileAccessMode.Read | FileAccessMode.AutoLoad : FileAccessMode.Default;
		using var list = files.Open(key, ClusteredStreamsPolicy.Default, accessMode);
		Assert.That(list.IsReadOnly, Is.EqualTo(readOnly));
		Assert.That(() => list.Add("three"), readOnly ? Throws.InstanceOf<NotSupportedException>() : Throws.Nothing);
		Assert.That(list[0], Is.EqualTo("one"));
		list.Rollback();
	}

	#region Inner Types

	/// <summary>A file and pages folder for one test, deleted when it is disposed.</summary>
	private sealed class TestFiles : IDisposable {
		public string File { get; } = Tools.FileSystem.GenerateTempFilename();

		public string Folder { get; } = Tools.FileSystem.GetTempEmptyDirectory(true);

		public EncryptedTransactionalList<string> Open(StreamEncryptionKey key, ClusteredStreamsPolicy policy, FileAccessMode accessMode = FileAccessMode.Default)
			=> new(Sphere10FrameworkFileDescriptor.From(File, Folder, containerPolicy: policy), key, new StringSerializer(Encoding.UTF8), accessMode: accessMode);

		public void Dispose() {
			Tools.Lambda.ActionIgnoringExceptions(() => System.IO.File.Delete(File));
			Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(Folder));
		}
	}

	#endregion

}
