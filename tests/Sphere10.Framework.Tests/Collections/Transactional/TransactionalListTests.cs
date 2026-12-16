// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Text;
using NUnit.Framework;
using System.IO;
using Sphere10.Framework.NUnit;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class TransactionalListTests {

	[Test]
	public void LoadWhenNotRequiredDoesntBreak_BugCase([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))))
		using (Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))))
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8), accessMode: FileAccessMode.OpenOrCreate)) {
			Assert.That(txnFile.RequiresLoad, Is.True);
			txnFile.Load();
			Assert.That(txnFile.RequiresLoad, Is.False);
			Assert.That( () => txnFile.Load(), Throws.Nothing);
		}
	}

	[Test]
	public void AddOne([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))))
		using (Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))))
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Hello World!");
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
			txnFile.Commit();
		}
	}


	[Test]
	public void IntegrationTests_Commit([Values(0, 1, 50)] int maxCapacity, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		const int StringMinSize = 0;
		const int StringMaxSize = 100;
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))))
		using (Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))))
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From( file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			AssertEx.ListIntegrationTest(txnFile, maxCapacity, (rng, i) => Tools.Array.Gen(i, rng.NextString(StringMinSize, StringMaxSize)));
			txnFile.Commit();
		}
	}

	[Test]
	public void IntegrationTests_Rollback([Values(0, 1, 50)] int maxCapacity, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		const int StringMinSize = 0;
		const int StringMaxSize = 100;
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))))
		using (Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))))
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy:policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			AssertEx.ListIntegrationTest(txnFile, maxCapacity, (rng, i) => Tools.Array.Gen(i, rng.NextString(StringMinSize, StringMaxSize)));
			txnFile.Rollback();
		}
	}


	[Test]
	public void CanLoadPreviouslyCommittedState([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);

		using var disposables = new Disposables();
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))));
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))));
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Hello World!");
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
			txnFile.Commit();
		}

		Assert.That(File.Exists(file), Is.EqualTo(true));
		Assert.That(Directory.Exists(dir), Is.EqualTo(true));
		Assert.That(Tools.FileSystem.CountDirectoryContents(dir), Is.EqualTo(0));

		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8), accessMode: FileAccessMode.OpenOrCreate)) {
			Assert.That(txnFile.RequiresLoad, Is.EqualTo(true));
			txnFile.Load();
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
		}
	}


	[Test]
	public void CanUpdatePreviouslyCommittedState([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);

		using var disposables = new Disposables();
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))));
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))));
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Hello World!");
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
			txnFile.Commit();
		}

		Assert.That(File.Exists(file), Is.EqualTo(true));
		Assert.That(Directory.Exists(dir), Is.EqualTo(true));
		Assert.That(Tools.FileSystem.CountDirectoryContents(dir), Is.EqualTo(0));

		// Update previous state
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Updated");
			txnFile.Commit();
		}

		Assert.That(File.Exists(file), Is.EqualTo(true));
		Assert.That(Directory.Exists(dir), Is.EqualTo(true));
		Assert.That(Tools.FileSystem.CountDirectoryContents(dir), Is.EqualTo(0));

		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8), accessMode: FileAccessMode.OpenOrCreate)) {
			Assert.That(txnFile.RequiresLoad, Is.EqualTo(true));
			txnFile.Load();
			Assert.That(txnFile.Count, Is.EqualTo(2));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
			Assert.That(txnFile[1], Is.EqualTo("Updated"));
		}

	}

	[Test]
	public void CanUpdatePreviouslyRolledBackState_1([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);

		using var disposables = new Disposables();
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))));
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))));
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Hello World!");
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
			txnFile.Commit();
		}

		Assert.That(File.Exists(file), Is.EqualTo(true));
		Assert.That(Directory.Exists(dir), Is.EqualTo(true));
		Assert.That(Tools.FileSystem.CountDirectoryContents(dir), Is.EqualTo(0));

		// Update previous state
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Updated");
			txnFile.Rollback();
		}

		Assert.That(File.Exists(file), Is.EqualTo(true));
		Assert.That(Directory.Exists(dir), Is.EqualTo(true));
		Assert.That(Tools.FileSystem.CountDirectoryContents(dir), Is.EqualTo(0));

		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8), accessMode: FileAccessMode.OpenOrCreate)) {
			Assert.That(txnFile.RequiresLoad, Is.EqualTo(true));
			txnFile.Load();
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
		}
	}

	[Test]
	public void CanUpdatePreviouslyAbandonedState_1([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);

		using var disposables = new Disposables();
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))));
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))));
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Hello World!");
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
			txnFile.Commit();
		}

		Assert.That(File.Exists(file), Is.EqualTo(true));
		Assert.That(Directory.Exists(dir), Is.EqualTo(true));
		Assert.That(Tools.FileSystem.CountDirectoryContents(dir), Is.EqualTo(0));


		// Update previous state
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Updated");
		}

		Assert.That(File.Exists(file), Is.EqualTo(true));
		Assert.That(Directory.Exists(dir), Is.EqualTo(true));
		Assert.That(Tools.FileSystem.CountDirectoryContents(dir), Is.EqualTo(0));

		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8), accessMode: FileAccessMode.OpenOrCreate)) {
			Assert.That(txnFile.RequiresLoad, Is.EqualTo(true));
			txnFile.Load();
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
		}
	}

	[Test]
	public void CanUpdatePreviouslyRolledBackState_2([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);

		using var disposables = new Disposables();
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))));
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))));
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Hello World!");
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
			txnFile.Rollback();
		}

		// Update previous state
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Updated");
			txnFile.Commit();
		}

		Assert.That(File.Exists(file), Is.EqualTo(true));
		Assert.That(Directory.Exists(dir), Is.EqualTo(true));
		Assert.That(Tools.FileSystem.CountDirectoryContents(dir), Is.EqualTo(0));

		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8), accessMode: FileAccessMode.OpenOrCreate)) {
			Assert.That(txnFile.RequiresLoad, Is.EqualTo(true));
			txnFile.Load();
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Updated"));
		}

	}

	[Test]
	public void RollbackReturnsToPreviousCommittedState_BeforeScopeCloses([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);

		using var disposables = new Disposables();
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))));
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))));
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Hello World!");
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
			txnFile.Commit();
		}

		// Update previous state
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Update(0, "Changed");
			txnFile.Add("Updated");
			Assert.That(txnFile[0], Is.EqualTo("Changed"));
			txnFile.Rollback();

			// ensure rollbacked state before scope exits
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
		}

	}

	[Test]
	public void RollbackReturnsToPreviousCommittedState_AfterScopeCloses([ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);

		using var disposables = new Disposables();
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))));
		disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir))));
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Add("Hello World!");
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
			txnFile.Commit();
		}

		// Update previous state
		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8))) {
			txnFile.Load();
			txnFile.Update(0, "Changed");
			txnFile.Add("Updated");
			txnFile.Rollback();
		}

		Assert.That(File.Exists(file), Is.EqualTo(true));
		Assert.That(Directory.Exists(dir), Is.EqualTo(true));
		Assert.That(Tools.FileSystem.CountDirectoryContents(dir), Is.EqualTo(0));

		using (var txnFile = new TransactionalList<string>(Sphere10FrameworkFileDescriptor.From(file, dir, containerPolicy: policy), new StringSerializer(Encoding.UTF8), accessMode: FileAccessMode.OpenOrCreate)) {
			Assert.That(txnFile.RequiresLoad, Is.EqualTo(true));
			txnFile.Load();
			Assert.That(txnFile.Count, Is.EqualTo(1));
			Assert.That(txnFile[0], Is.EqualTo("Hello World!"));
		}

	}

	/// <summary>Verifies that a list on a file opened with read access refuses each change when it is made, and a writable one accepts it.</summary>
	[Test]
	public void FileOpenedForReadingRefusesChanges([Values] bool readOnly, [Values] ListChange change) {
		// Commit two items
		var file = Tools.FileSystem.GenerateTempFilename();
		var dir = Tools.FileSystem.GetTempEmptyDirectory(true);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))))
		using (Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(dir)))) {
			using (var stored = OpenFile(FileAccessMode.Default)) {
				stored.Load();
				stored.AddRange(new[] { "one", "two" });
				stored.Commit();
			}

			// The access mode decides whether the change is accepted, and a refused change leaves the items as they were
			using var list = OpenFile(readOnly ? FileAccessMode.Read | FileAccessMode.AutoLoad : FileAccessMode.Default | FileAccessMode.AutoLoad);
			Assert.That(list.IsReadOnly, Is.EqualTo(readOnly));
			Assert.That(() => Make(list, change), readOnly ? Throws.InstanceOf<NotSupportedException>() : Throws.Nothing);
			if (readOnly)
				Assert.That(list, Is.EqualTo(new[] { "one", "two" }));
			list.Rollback();

			TransactionalList<string> OpenFile(FileAccessMode mode)
				=> new(Sphere10FrameworkFileDescriptor.From(file, dir), new StringSerializer(Encoding.UTF8), accessMode: mode);
		}
	}

	#region Auxiliary methods

	// Makes one change to a list of the items "one" and "two"
	private static void Make(TransactionalList<string> list, ListChange change) {
		switch (change) {
			case ListChange.Add:
				list.Add("three");
				break;
			case ListChange.AddRange:
				list.AddRange(new[] { "three", "four" });
				break;
			case ListChange.Insert:
				list.Insert(0, "zero");
				break;
			case ListChange.Update:
				list.Update(0, "first");
				break;
			case ListChange.Remove:
				list.Remove("one");
				break;
			case ListChange.RemoveMissing:
				list.Remove("three");
				break;
			case ListChange.RemoveAt:
				list.RemoveAt(0);
				break;
			case ListChange.RemoveRange:
				list.RemoveRange(0, 2);
				break;
			case ListChange.Clear:
				list.Clear();
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(change), change, null);
		}
	}

	#endregion

	#region Inner Types

	/// <summary>A change to a stored list.</summary>
	public enum ListChange {

		/// <summary>Adds an item.</summary>
		Add,

		/// <summary>Adds several items.</summary>
		AddRange,

		/// <summary>Inserts an item at the start.</summary>
		Insert,

		/// <summary>Replaces the first item.</summary>
		Update,

		/// <summary>Removes an item the list has.</summary>
		Remove,

		/// <summary>Removes an item the list lacks.</summary>
		RemoveMissing,

		/// <summary>Removes the first item.</summary>
		RemoveAt,

		/// <summary>Removes both items.</summary>
		RemoveRange,

		/// <summary>Removes every item.</summary>
		Clear
	}

	#endregion

}
