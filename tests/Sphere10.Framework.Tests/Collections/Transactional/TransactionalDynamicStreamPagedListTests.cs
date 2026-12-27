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

namespace Sphere10.Framework.Tests;

/// <summary>Commits, rolls back, closes and reopens a <see cref="TransactionalDynamicStreamPagedList{TItem}"/> over a temporary file with small file pages.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class TransactionalDynamicStreamPagedListTests {

	/// <summary>Keeps committed items of different sizes over several pages, and reads them back once the file is opened again.</summary>
	[Test]
	public void CommittedItemsSurviveReopen([Values(1, 3, 100)] int pageSize) {
		// Commit items of growing size
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var serializer = new StringSerializer(Encoding.UTF8);
		var items = Enumerable.Range(0, 20).Select(i => new string((char)('a' + i), i)).ToArray();
		using (var list = new TransactionalDynamicStreamPagedList<string>(fileDescriptor, serializer, pageSize)) {
			list.AddRange(items);
			list.Commit();
		}

		// The file holds every item, and no uncommitted page is left beside it
		Assert.That(Tools.FileSystem.CountDirectoryContents(fileDescriptor.PagesDirectoryPath), Is.Zero);
		using (var list = new TransactionalDynamicStreamPagedList<string>(fileDescriptor, serializer, pageSize))
			Assert.That(list.ToArray(), Is.EqualTo(items));
	}

	/// <summary>Rolls back items removed and added since the last commit, so the list reads the committed items again and appends after them.</summary>
	[Test]
	public void RollbackRestoresTheCommittedItems([Values(1, 3, 100)] int pageSize) {
		// Commit five items, then remove two and add three without committing
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var serializer = new StringSerializer(Encoding.UTF8);
		var committed = new[] { "alpha", "beta", "gamma", "delta", "epsilon" };
		using (var list = new TransactionalDynamicStreamPagedList<string>(fileDescriptor, serializer, pageSize)) {
			list.AddRange(committed);
			list.Commit();
			list.RemoveRange(3, 2);
			list.AddRange("zeta", "eta", "theta");
			list.Rollback();

			// The list reads the committed items, and an item added after the rollback follows them
			Assert.That(list.ToArray(), Is.EqualTo(committed));
			list.Add("omega");
			list.Commit();
		}

		// The file holds the committed items and the one added after the rollback
		using (var list = new TransactionalDynamicStreamPagedList<string>(fileDescriptor, serializer, pageSize))
			Assert.That(list.ToArray(), Is.EqualTo(committed.Append("omega").ToArray()));
	}

	/// <summary>Rolls back a list whose file was never committed to an empty list that still takes new items.</summary>
	[Test]
	public void RollbackOfANewFileEmptiesTheList() {
		// Add items to a new file and roll them back
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var serializer = new StringSerializer(Encoding.UTF8);
		using (var list = new TransactionalDynamicStreamPagedList<string>(fileDescriptor, serializer, 2)) {
			list.AddRange("one", "two", "three");
			list.Rollback();
			Assert.That(list.Count, Is.Zero);

			// The empty list takes new items, which a commit keeps
			list.Add("four");
			list.Commit();
		}

		// The file holds the item added after the rollback
		using (var list = new TransactionalDynamicStreamPagedList<string>(fileDescriptor, serializer, 2))
			Assert.That(list.ToArray(), Is.EqualTo(new[] { "four" }));
	}

	/// <summary>Discards items that were never committed when the list closes its file.</summary>
	[Test]
	public void DisposingWithoutCommitDiscardsTheChanges() {
		// Commit one item, then add another and close the file without committing
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var serializer = new StringSerializer(Encoding.UTF8);
		using (var list = new TransactionalDynamicStreamPagedList<string>(fileDescriptor, serializer, 10)) {
			list.Add("kept");
			list.Commit();
			list.Add("discarded");
		}

		// Only the committed item is in the file, and no uncommitted page is left beside it
		Assert.That(Tools.FileSystem.CountDirectoryContents(fileDescriptor.PagesDirectoryPath), Is.Zero);
		using (var list = new TransactionalDynamicStreamPagedList<string>(fileDescriptor, serializer, 10))
			Assert.That(list.ToArray(), Is.EqualTo(new[] { "kept" }));
	}

	/// <summary>Raises the rollback event once the list has read the reverted pages.</summary>
	[Test]
	public void RolledBackHandlersSeeTheRevertedItems() {
		// Commit two items, add a third, and record what a rollback handler reads
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using var list = new TransactionalDynamicStreamPagedList<string>(fileDescriptor, new StringSerializer(Encoding.UTF8), 10);
		list.AddRange("first", "second");
		list.Commit();
		list.Add("third");
		string[] itemsSeen = null;
		list.RolledBack += () => itemsSeen = list.ToArray();
		list.Rollback();

		// The handler read the committed items alone
		Assert.That(itemsSeen, Is.EqualTo(new[] { "first", "second" }));
	}

	/// <summary>Releases the file it opened when loading fails, so the file opens again at once.</summary>
	[Test]
	public void FailedLoadReleasesTheFile() {
		// The file holds bytes that are no list
		using var tempFile = CreateTempFile(out var fileDescriptor);
		File.WriteAllBytes(fileDescriptor.Path, Tools.Array.Gen(300, (byte)0xFF));

		// Opening the list fails, and nothing holds the file afterwards
		Assert.That(
			() => new TransactionalDynamicStreamPagedList<string>(fileDescriptor, new StringSerializer(Encoding.UTF8), 10),
			Throws.InstanceOf<InvalidDataFormatException>()
		);
		using (File.Open(fileDescriptor.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}
	}

	// Names a temporary file whose 64-byte pages swap through 256 bytes of memory, and an empty folder for its uncommitted pages, both deleted with the scope
	private static IDisposable CreateTempFile(out Sphere10FrameworkFileDescriptor fileDescriptor) {
		var file = Tools.FileSystem.GenerateTempFilename();
		var pagesDirectory = Tools.FileSystem.GetTempEmptyDirectory(true);
		fileDescriptor = Sphere10FrameworkFileDescriptor.From(file, pagesDirectory, pageSize: 64, maxMemory: 256);
		return new Disposables(
			Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => File.Delete(file))),
			Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(pagesDirectory)))
		);
	}
}
