// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Specifies inserting and removing bytes anywhere in paged byte buffers.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class PagedBufferInsertRemoveTests {

	[Test]
	public void InsertAnywhereMatchesAList([Values] StorageType storage, [Values(1, 7, 57)] int pageSize, [Values(1, 2, 100)] int maxOpenPages) {
		var random = new Random(31337);
		var expected = new List<byte>(random.NextBytes(3 * pageSize + 1));
		using var cleanup = CreateBuffer(storage, pageSize, maxOpenPages * (long)pageSize, out var buffer);
		buffer.AddRange(expected.ToArray().AsSpan());
		foreach (var length in new[] { 1, pageSize, 2 * pageSize + 3 })
			foreach (var position in Enum.GetValues<Position>()) {
				var index = ToIndex(position, expected.Count, pageSize);
				var items = random.NextBytes(length);
				buffer.InsertRange(index, items.AsSpan());
				expected.InsertRange(index, items);
				Assert.That(buffer.ToArray(), Is.EqualTo(expected.ToArray()), $"Inserting {length} bytes at {position}");
			}
	}

	[Test]
	public void RemoveAnywhereMatchesAList([Values] StorageType storage, [Values(1, 7, 57)] int pageSize, [Values(1, 2, 100)] int maxOpenPages) {
		var random = new Random(31337);
		var expected = new List<byte>(random.NextBytes(12 * pageSize + 20));
		using var cleanup = CreateBuffer(storage, pageSize, maxOpenPages * (long)pageSize, out var buffer);
		buffer.AddRange(expected.ToArray().AsSpan());
		foreach (var length in new[] { 1, pageSize, pageSize + 2 })
			foreach (var position in new[] { Position.Start, Position.InsidePage, Position.PageBoundary, Position.LastIndex }) {
				var index = ToIndex(position, expected.Count, pageSize);
				var count = Math.Min(length, expected.Count - index);
				buffer.RemoveRange(index, count);
				expected.RemoveRange(index, count);
				Assert.That(buffer.ToArray(), Is.EqualTo(expected.ToArray()), $"Removing {count} bytes at {position}");
			}

		// Remove the whole tail after the first byte
		buffer.RemoveRange(1, buffer.Count - 1);
		expected.RemoveRange(1, expected.Count - 1);
		Assert.That(buffer.ToArray(), Is.EqualTo(expected.ToArray()));
	}

	[Test]
	public void EmptyInsertAndRemoveInsideChangeNothing([Values] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 4, 8, out var buffer);
		var expected = Enumerable.Range(1, 10).Select(value => (byte)value).ToArray();
		buffer.AddRange(expected.AsSpan());
		buffer.InsertRange(5, ReadOnlySpan<byte>.Empty);
		buffer.RemoveRange(5, 0);
		Assert.That(buffer.ToArray(), Is.EqualTo(expected));
	}

	[Test]
	public void SingleItemInsertAndRemoveAtWorkInside([Values] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 4, 8, out var buffer);
		var expected = Enumerable.Range(1, 10).Select(value => (byte)value).ToList();
		buffer.AddRange(expected.ToArray().AsSpan());
		buffer.Insert(5, 50);
		expected.Insert(5, 50);
		buffer.RemoveAt(2);
		expected.RemoveAt(2);
		buffer.InsertRange(3, (IEnumerable<byte>)new byte[] { 30, 31 });
		expected.InsertRange(3, new byte[] { 30, 31 });
		Assert.That(buffer.ToArray(), Is.EqualTo(expected.ToArray()));
	}

	[Test]
	public void InsertFromAPageOfTheSameBufferGivesTheOriginalBytes([Values] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 8 * 100, out var buffer);
		var expected = Enumerable.Range(0, 40).Select(value => (byte)value).ToList();
		buffer.AddRange(expected.ToArray().AsSpan());
		var page = buffer.Pages[1];
		var items = page.ReadSpan(page.StartIndex, page.Count);
		expected.InsertRange(4, items.ToArray());
		buffer.InsertRange(4, items);
		Assert.That(buffer.ToArray(), Is.EqualTo(expected.ToArray()));
	}

	[Test]
	public void TransactionalInnerChangesRollBackAndCommit() {
		var directory = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(directory);
		var descriptor = TransactionalFileDescriptor.From(Path.Combine(directory, "data.bin"), 7, 14);
		var original = Enumerable.Range(0, 30).Select(value => (byte)value).ToArray();
		var inserted = new byte[] { 200, 201, 202 };
		var expected = new List<byte>(original);
		expected.InsertRange(10, inserted);
		expected.RemoveRange(2, 5);
		using (var buffer = new TransactionalFileMappedBuffer(descriptor)) {
			buffer.AddRange(original.AsSpan());
			buffer.Commit();
			buffer.InsertRange(10, inserted.AsSpan());
			buffer.RemoveRange(2, 5);
			buffer.Rollback();
			Assert.That(buffer.ToArray(), Is.EqualTo(original));
			buffer.InsertRange(10, inserted.AsSpan());
			buffer.RemoveRange(2, 5);
			buffer.Commit();
		}
		using var reopened = new TransactionalFileMappedBuffer(descriptor);
		if (reopened.RequiresLoad)
			reopened.Load();
		Assert.That(reopened.ToArray(), Is.EqualTo(expected.ToArray()));
	}

	[Test]
	public void AMoveAbandonedPartwayRollsBackWhenTheFileReopens([Values] bool insert) {
		// A committed file of five pages in a two-page cache
		var directory = Tools.FileSystem.GetTempEmptyDirectory();
		var snapshot = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = new Disposables(Tools.Scope.DeleteDirOnDispose(directory), Tools.Scope.DeleteDirOnDispose(snapshot));
		var descriptor = TransactionalFileDescriptor.From(Path.Combine(directory, "data.bin"), 8, 16);
		var pagesDirectory = TransactionalFileMappedBuffer.GetPagesDirectoryPath(descriptor);
		var original = Enumerable.Range(0, 40).Select(value => (byte)value).ToArray();
		using (var buffer = new TransactionalFileMappedBuffer(descriptor)) {
			buffer.AddRange(original.AsSpan());
			buffer.Commit();

			// The second page saved during the move ends the process, after some moved pages reached the disk
			var saves = 0;
			var ending = true;
			buffer.PageSaved += (_, _) => {
				if (ending && ++saves == 2)
					throw new IOException("The process ended here.");
			};
			Assert.That(() => {
				if (insert)
					buffer.InsertRange(2, new byte[] { 99 }.AsSpan());
				else
					buffer.RemoveRange(2, 1);
			}, Throws.TypeOf<IOException>());

			// Keep the pages folder as the process left it, before disposal rolls it back
			Tools.FileSystem.CopyDirectory(pagesDirectory, snapshot);
			ending = false;
		}

		// Reopening over the pages the process left rolls the half-finished move back
		Tools.FileSystem.CopyDirectory(snapshot, pagesDirectory);
		using var reopened = new TransactionalFileMappedBuffer(descriptor);
		if (reopened.RequiresLoad)
			reopened.Load();
		Assert.That(reopened.ToArray(), Is.EqualTo(original));
		Assert.That(reopened.Dirty, Is.False);
	}

	/// <summary>Creates a paged byte buffer of the given storage, and returns what disposes it and deletes its files.</summary>
	internal static IDisposable CreateBuffer(StorageType storage, int pageSize, long maxMemory, out IMemoryPagedBuffer buffer) {
		switch (storage) {
			case StorageType.MemoryPaged:
				var paged = new MemoryPagedBuffer(pageSize, maxMemory);
				buffer = paged;
				return paged;
			case StorageType.StreamBacked:
				var stream = new MemoryStream();
				var streamBacked = new MemoryPagedBuffer(stream, pageSize, maxMemory);
				buffer = streamBacked;
				return new Disposables(streamBacked, stream);
			case StorageType.File:
				var fileName = Tools.FileSystem.GetTempFileName(false);
				var file = new FileMappedBuffer(PagedFileDescriptor.From(fileName, pageSize, maxMemory));
				buffer = file;
				return new Disposables(file, Tools.Scope.DeleteFileOnDispose(fileName));
			case StorageType.Transactional:
				var directory = Tools.FileSystem.GetTempEmptyDirectory();
				var transactional = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(Path.Combine(directory, "data.bin"), pageSize, maxMemory));
				buffer = transactional;
				return new Disposables(transactional, Tools.Scope.DeleteDirOnDispose(directory));
			default:
				throw new ArgumentOutOfRangeException(nameof(storage));
		}
	}

	private static int ToIndex(Position position, int count, int pageSize) => position switch {
		Position.Start => 0,
		Position.InsidePage => Math.Min(pageSize + pageSize / 2, count),
		Position.PageBoundary => Math.Min(pageSize, count),
		Position.LastIndex => Math.Max(count - 1, 0),
		_ => count
	};

	#region Inner Types

	/// <summary>The paged byte buffers under test.</summary>
	public enum StorageType {
		MemoryPaged,
		StreamBacked,
		File,
		Transactional
	}

	/// <summary>Where in the buffer an insert or remove starts.</summary>
	public enum Position {
		Start,
		InsidePage,
		PageBoundary,
		LastIndex,
		End
	}

	#endregion
}
