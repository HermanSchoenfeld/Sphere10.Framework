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

/// <summary>Specifies views over a buffer's bytes.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class BufferSpanScopeTests {
	private static readonly StorageType[] PagedStorage = { StorageType.MemoryPaged, StorageType.StreamBacked, StorageType.File, StorageType.Transactional };

	[Test]
	public void WritesThroughAViewReachTheBuffer([Values] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 8 * 4, out var buffer);
		buffer.AddRange(new byte[20].AsSpan());
		using (var view = buffer.EnterSpanScope(9, 3)) {
			view.Span[0] = 1;
			view.Span[1] = 2;
			view.Span[2] = 3;
			Assert.That(buffer[10], Is.EqualTo(2), "Writes must be visible while the view is open.");
		}
		Assert.That(buffer.ReadRange(9, 3).ToArray(), Is.EqualTo(new byte[] { 1, 2, 3 }));
		Assert.That(buffer[10], Is.EqualTo(2));
	}

	[Test]
	public void RangeAndIndexOverloadsViewTheSameBytes([Values] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 8 * 4, out var buffer);
		buffer.AddRange(Enumerable.Range(0, 12).Select(value => (byte)value).ToArray().AsSpan());
		using (var view = buffer.EnterReadOnlySpanScope(9..11))
			Assert.That(view.Span.ToArray(), Is.EqualTo(new byte[] { 9, 10 }));
		using (var view = buffer.EnterReadOnlySpanScope(^3))
			Assert.That(view.Span.ToArray(), Is.EqualTo(new byte[] { 9, 10, 11 }));
		using (var view = buffer.EnterSpanScope(^2))
			view.Span.Fill(0);
		using (var view = buffer.EnterSpanScope(8..9))
			view.Span[0] = 0;
		Assert.That(buffer.ReadRange(8, 4).ToArray(), Is.EqualTo(new byte[] { 0, 9, 0, 0 }));
	}

	[Test]
	public void WritesThroughAViewSurviveEvictionAndFlush([ValueSource(nameof(PagedStorage))] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 8, out var buffer);
		var paged = (IMemoryPagedBuffer)buffer;
		buffer.AddRange(new byte[20].AsSpan());
		using (var view = buffer.EnterSpanScope(2, 4))
			view.Span.Fill(7);

		// Reading the other pages evicts page 0 from the one-page cache
		Assert.That(buffer.ReadRange(8, 12).ToArray(), Is.All.Zero);
		Assert.That(paged.Pages[0].State, Is.EqualTo(PageState.Unloaded));
		Assert.That(buffer.ReadRange(0, 8).ToArray(), Is.EqualTo(new byte[] { 0, 0, 7, 7, 7, 7, 0, 0 }));

		// Flushing unloads the page that a view wrote
		using (var view = buffer.EnterSpanScope(16, 2))
			view.Span.Fill(9);
		paged.Flush();
		Assert.That(paged.Pages[2].State, Is.EqualTo(PageState.Unloaded));
		Assert.That(buffer.ReadRange(16, 4).ToArray(), Is.EqualTo(new byte[] { 9, 9, 0, 0 }));
	}

	[Test]
	public void WritesThroughAViewPersistInAFile() {
		var fileName = Tools.FileSystem.GetTempFileName(false);
		using var cleanup = Tools.Scope.DeleteFileOnDispose(fileName);
		using (var buffer = new FileMappedBuffer(PagedFileDescriptor.From(fileName, 8, 16))) {
			buffer.AddRange(new byte[20].AsSpan());
			using (var view = buffer.EnterSpanScope(10, 3))
				view.Span.Fill(5);
		}
		using var reopened = new FileMappedBuffer(PagedFileDescriptor.From(fileName, 8, 16));
		if (reopened.RequiresLoad)
			reopened.Load();
		Assert.That(reopened.ReadRange(8, 8).ToArray(), Is.EqualTo(new byte[] { 0, 0, 5, 5, 5, 0, 0, 0 }));
	}

	[Test]
	public void WritesThroughAViewCommitAndRollBack() {
		var directory = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(directory);
		var descriptor = TransactionalFileDescriptor.From(Path.Combine(directory, "data.bin"), 8, 16);
		using (var buffer = new TransactionalFileMappedBuffer(descriptor)) {
			buffer.AddRange(new byte[20].AsSpan());
			buffer.Commit();
			using (var view = buffer.EnterSpanScope(10, 3))
				view.Span.Fill(6);
			buffer.Rollback();
			Assert.That(buffer.ReadRange(8, 8).ToArray(), Is.All.Zero);
			using (var view = buffer.EnterSpanScope(10, 3))
				view.Span.Fill(5);
			buffer.Commit();
		}
		using var reopened = new TransactionalFileMappedBuffer(descriptor);
		if (reopened.RequiresLoad)
			reopened.Load();
		Assert.That(reopened.ReadRange(8, 8).ToArray(), Is.EqualTo(new byte[] { 0, 0, 5, 5, 5, 0, 0, 0 }));
	}

	[Test]
	public void WritesAfterASaveWhileTheViewIsOpenPersist([ValueSource(nameof(PagedStorage))] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 16, out var buffer);
		var paged = (IMemoryPagedBuffer)buffer;
		buffer.AddRange(new byte[20].AsSpan());
		using (var view = buffer.EnterSpanScope(8, 4)) {
			view.Span[0] = 1;
			paged.Save();
			Assert.That(paged.Pages[1].Dirty, Is.False);
			view.Span[1] = 2;
		}
		Assert.That(paged.Pages[1].Dirty, Is.True, "Closing the view must mark its page dirty again.");
		paged.Flush();
		Assert.That(paged.Pages[1].State, Is.EqualTo(PageState.Unloaded));
		Assert.That(buffer.ReadRange(8, 4).ToArray(), Is.EqualTo(new byte[] { 1, 2, 0, 0 }));
	}

	[Test]
	public void ViewsMustLieWithinOnePage([ValueSource(nameof(PagedStorage))] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 32, out var buffer);
		var bytes = Enumerable.Range(0, 20).Select(value => (byte)value).ToArray();
		buffer.AddRange(bytes.AsSpan());
		Assert.That(() => buffer.EnterSpanScope(6, 4), Throws.ArgumentException);
		Assert.That(() => buffer.EnterReadOnlySpanScope(15, 2), Throws.ArgumentException);
		using (var view = buffer.EnterReadOnlySpanScope(0, 1))
			Assert.That(view.Span.ToArray(), Is.EqualTo(bytes[..1]));
		using (var view = buffer.EnterReadOnlySpanScope(19, 1))
			Assert.That(view.Span.ToArray(), Is.EqualTo(bytes[19..]));
		using (var view = buffer.EnterSpanScope(8, 8))
			Assert.That(view.Span.ToArray(), Is.EqualTo(bytes[8..16]));
		using (var view = buffer.EnterReadOnlySpanScope(16, 4))
			Assert.That(view.Span.ToArray(), Is.EqualTo(bytes[16..]));
	}

	[Test]
	public void ViewsOutOfBoundsThrowAsReadsDo([Values] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 32, out var buffer);
		buffer.AddRange(new byte[20].AsSpan());
		var readError = Assert.Catch(() => buffer.ReadRange(18, new byte[5].AsSpan()));
		Assert.That(() => buffer.EnterSpanScope(18, 5), Throws.TypeOf(readError.GetType()));
		Assert.That(() => buffer.EnterReadOnlySpanScope(18, 5), Throws.TypeOf(readError.GetType()));
		Assert.That(() => buffer.EnterSpanScope(-1, 1), Throws.InstanceOf<ArgumentException>());
	}

	[Test]
	public void EmptyViewsPinNothingAndRaiseNoPageEvents([ValueSource(nameof(PagedStorage))] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 8, out var buffer);
		var paged = (IMemoryPagedBuffer)buffer;
		using (var view = buffer.EnterSpanScope(0, 0))
			Assert.That(view.Span.IsEmpty, Is.True);
		buffer.AddRange(new byte[20].AsSpan());
		var events = RecordPageEvents(paged);
		using (var view = buffer.EnterSpanScope(20, 0))
			Assert.That(view.Span.IsEmpty, Is.True);
		using (buffer.EnterReadOnlySpanScope(8, 0)) {
		}
		Assert.That(events, Is.Empty);

		// An empty view holds no page, so the layout may change while it is open
		using (buffer.EnterSpanScope(4, 0)) {
			buffer.Clear();
			buffer.AddRange(new byte[12].AsSpan());
			paged.Flush();
		}
		Assert.That(buffer.Count, Is.EqualTo(12));
	}

	[Test]
	public void AViewPinsItsPage([ValueSource(nameof(PagedStorage))] StorageType storage) {
		// With a one-page cache, another page cannot open while the view holds its page
		using (CreateBuffer(storage, 8, 8, out var buffer)) {
			buffer.AddRange(new byte[20].AsSpan());
			using (buffer.EnterReadOnlySpanScope(0, 8))
				Assert.That(() => buffer.ReadRange(8, 1).ToArray(), Throws.InvalidOperationException);
			Assert.That(buffer.ReadRange(8, 1).ToArray(), Is.EqualTo(new byte[1]));
		}

		// With a two-page cache, heavy use of other pages leaves the viewed page loaded
		using (CreateBuffer(storage, 8, 16, out var buffer)) {
			var paged = (IMemoryPagedBuffer)buffer;
			buffer.AddRange(new byte[40].AsSpan());
			using (buffer.EnterReadOnlySpanScope(0, 8)) {
				for (var round = 0; round < 3; round++)
					for (var page = 1; page < 5; page++)
						Assert.That(buffer[page * 8], Is.Zero);
				Assert.That(paged.Pages[0].State, Is.EqualTo(PageState.Loaded));
			}
		}
	}

	[Test]
	public void ViewsClosedOutOfOrderKeepThePagePinnedUntilTheLastCloses([ValueSource(nameof(PagedStorage))] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 8, out var buffer);
		var paged = (IMemoryPagedBuffer)buffer;
		buffer.AddRange(new byte[20].AsSpan());
		var first = buffer.EnterSpanScope(0, 4);
		var second = buffer.EnterReadOnlySpanScope(2, 4);
		first.Dispose();
		try {
			Assert.That(() => buffer.ReadRange(8, 1).ToArray(), Throws.InvalidOperationException);
			Assert.That(paged.Pages[0].State, Is.EqualTo(PageState.Loaded));
		} finally {
			second.Dispose();
		}
		Assert.That(buffer.ReadRange(8, 1).ToArray(), Is.EqualTo(new byte[1]));
		Assert.That(paged.Pages[0].State, Is.EqualTo(PageState.Unloaded));
	}

	[Test]
	public void LayoutChangesThrowWhileAViewIsOpen([ValueSource(nameof(PagedStorage))] StorageType storage, [Values] LayoutChange change) {
		using var cleanup = CreateBuffer(storage, 8, 32, out var buffer);
		var original = Enumerable.Range(0, 20).Select(value => (byte)value).ToArray();
		buffer.AddRange(original.AsSpan());
		var view = buffer.EnterReadOnlySpanScope(8, 4);
		try {
			Assert.That(() => ChangeLayout(buffer, change), Throws.InvalidOperationException);
			Assert.That(buffer.ToArray(), Is.EqualTo(original));
			Assert.That(view.Span.ToArray(), Is.EqualTo(original[8..12]));
		} finally {
			view.Dispose();
		}
		Assert.That(() => ChangeLayout(buffer, change), Throws.Nothing);
	}

	[Test]
	public void DisposeThrowsWhileAViewIsOpenAndDisposesNothing([ValueSource(nameof(PagedStorage))] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 32, out var buffer);
		buffer.AddRange(new byte[20].AsSpan());
		using (buffer.EnterReadOnlySpanScope(8, 4)) {
			Assert.That(() => ((IDisposable)buffer).Dispose(), Throws.InvalidOperationException);
			Assert.That(buffer.Count, Is.EqualTo(20));
			Assert.That(buffer.ReadRange(0, 20).ToArray(), Is.All.Zero);
		}
	}

	[Test]
	public void AFailedDisposeLeavesTheBackingStreamOpen() {
		using var stream = new MemoryStream();
		var buffer = new MemoryPagedBuffer(stream, 8, 32, leaveOpen: false);
		buffer.AddRange(new byte[20].AsSpan());
		var view = buffer.EnterSpanScope(8, 4);
		Assert.That(() => buffer.Dispose(), Throws.InvalidOperationException);
		Assert.That(stream.CanRead, Is.True);
		view.Dispose();
		buffer.Dispose();
		Assert.That(stream.CanRead, Is.False);
	}

	[Test]
	public void AFailedDisposeWithoutFlushKeepsThePagesFolder() {
		var directory = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(directory);
		var descriptor = TransactionalFileDescriptor.From(Path.Combine(directory, "data.bin"), 8, 32);
		var buffer = new TransactionalFileMappedBuffer(descriptor) { FlushOnDispose = false };
		buffer.AddRange(Enumerable.Range(0, 20).Select(value => (byte)value).ToArray().AsSpan());
		buffer.Commit();
		var entries = ListFilesAndFolders(directory);
		var view = buffer.EnterReadOnlySpanScope(8, 4);
		Assert.That(() => buffer.Dispose(), Throws.InvalidOperationException);
		Assert.That(ListFilesAndFolders(directory), Is.EqualTo(entries), "A refused dispose may not remove the empty folder of uncommitted pages.");

		// Once the view closes the buffer keeps working and disposes normally
		view.Dispose();
		buffer.UpdateRange(2, new byte[] { 99 }.AsSpan());
		buffer.Commit();
		buffer.Dispose();
		using var reopened = new TransactionalFileMappedBuffer(descriptor);
		Assert.That(reopened[2], Is.EqualTo(99));
	}

	[Test]
	public void CommitAndRollbackThrowWhileAViewIsOpenAndWriteNothing([Values] bool commit) {
		var directory = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(directory);
		using var buffer = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(Path.Combine(directory, "data.bin"), 8, 32));
		buffer.AddRange(Enumerable.Range(0, 20).Select(value => (byte)value).ToArray().AsSpan());
		buffer.Commit();
		buffer.UpdateRange(2, new byte[] { 99 }.AsSpan());
		var files = ListFilesAndFolders(directory);
		var notifications = 0;
		buffer.Committing += () => notifications++;
		buffer.RollingBack += () => notifications++;
		var view = buffer.EnterReadOnlySpanScope(8, 4);
		try {
			Assert.That(() => EndTransaction(buffer, commit), Throws.InvalidOperationException);
			Assert.That(ListFilesAndFolders(directory), Is.EqualTo(files), "No page file or marker may be written.");
			Assert.That(notifications, Is.Zero, "Listeners must not hear of a transaction that did not start.");
			Assert.That(buffer[2], Is.EqualTo(99));
		} finally {
			view.Dispose();
		}
		EndTransaction(buffer, commit);
		Assert.That(notifications, Is.EqualTo(1));
		Assert.That(buffer[2], Is.EqualTo(commit ? 99 : 2));
	}

	[Test]
	public void AppendsUpdatesAndSavesWorkWhileAViewIsOpen([ValueSource(nameof(PagedStorage))] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 32, out var buffer);
		var paged = (IMemoryPagedBuffer)buffer;
		buffer.AddRange(new byte[12].AsSpan());
		using (var view = buffer.EnterSpanScope(8, 4)) {
			buffer.AddRange(new byte[] { 1, 2 }.AsSpan());
			buffer.ExpandBy(10);
			buffer.UpdateRange(9, new byte[] { 5 }.AsSpan());
			paged.Save();
			Assert.That(view.Span[1], Is.EqualTo(5), "The view must see updates to its page.");
			view.Span[0] = 4;
			Assert.That(buffer[8], Is.EqualTo(4), "The page's bytes must stay in place when it grows.");
		}
		Assert.That(buffer.Count, Is.EqualTo(24));
		Assert.That(buffer.ReadRange(8, 6).ToArray(), Is.EqualTo(new byte[] { 4, 5, 0, 0, 1, 2 }));
	}

	[Test]
	public void AnUpdateThatCannotOpenAPageChangesNothing([ValueSource(nameof(PagedStorage))] StorageType storage) {
		// The view pins page 0 in a one-page cache, so no other page can open
		using var cleanup = CreateBuffer(storage, 8, 8, out var buffer);
		var original = Enumerable.Range(0, 20).Select(value => (byte)value).ToArray();
		buffer.AddRange(original.AsSpan());
		using (buffer.EnterReadOnlySpanScope(0, 4)) {
			Assert.That(() => buffer.UpdateRange(8, new byte[] { 99 }.AsSpan()), Throws.InvalidOperationException);
			Assert.That(() => buffer.UpdateRange(6, new byte[] { 99, 99, 99 }.AsSpan()), Throws.InvalidOperationException);
			Assert.That(buffer.Count, Is.EqualTo(20));
		}

		// Neither update wrote anything, not even the part that falls in the pinned page
		Assert.That(buffer.ToArray(), Is.EqualTo(original));
	}

	[Test]
	public void AnAppendThatCannotOpenAPageChangesNothing([ValueSource(nameof(PagedStorage))] StorageType storage) {
		// The view pins page 0 in a one-page cache, so an append fits only in what is left of page 0
		using (CreateBuffer(storage, 8, 8, out var buffer)) {
			var paged = (IMemoryPagedBuffer)buffer;
			buffer.AddRange(new byte[] { 1, 2, 3, 4 }.AsSpan());
			using (buffer.EnterReadOnlySpanScope(0, 4)) {
				Assert.That(() => buffer.AddRange(new byte[] { 5, 6, 7, 8, 9 }.AsSpan()), Throws.InvalidOperationException);
				Assert.That(() => buffer.ExpandBy(5), Throws.InvalidOperationException);
				Assert.That(buffer.Count, Is.EqualTo(4));
				Assert.That(paged.Pages.Count, Is.EqualTo(1), "A refused append may not leave an empty page.");
				buffer.AddRange(new byte[] { 5, 6, 7, 8 }.AsSpan());
			}
			Assert.That(buffer.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
		}

		// Nor can an append open a last page that is not cached
		using (CreateBuffer(storage, 8, 8, out var buffer)) {
			var paged = (IMemoryPagedBuffer)buffer;
			buffer.AddRange(new byte[20].AsSpan());
			using (buffer.EnterReadOnlySpanScope(0, 4)) {
				Assert.That(() => buffer.AddRange(new byte[] { 1 }.AsSpan()), Throws.InvalidOperationException);
				Assert.That(buffer.Count, Is.EqualTo(20));
				Assert.That(paged.Pages.Count, Is.EqualTo(3));
			}
			Assert.That(buffer.ToArray(), Is.All.Zero);
		}
	}

	[Test]
	public void GrowthOfManyBlocksThatCannotOpenAPageChangesNothing([ValueSource(nameof(PagedStorage))] StorageType storage, [Values] bool expandTo) {
		// Views pin both pages of a two-page cache, and the growth would fit its first block of zeros in what is left of the last page
		const int pageSize = 128 * 1024;
		using (CreateBuffer(storage, pageSize, 2 * pageSize, out var buffer)) {
			var paged = (IMemoryPagedBuffer)buffer;
			buffer.AddRange(new byte[pageSize + 28 * 1024].AsSpan());
			var count = buffer.Count;
			using (buffer.EnterReadOnlySpanScope(0, 1))
			using (buffer.EnterReadOnlySpanScope(pageSize, 1)) {
				Assert.That(() => {
					if (expandTo)
						buffer.ExpandTo(count + 120 * 1024);
					else
						buffer.ExpandBy(120 * 1024);
				}, Throws.InvalidOperationException);
				Assert.That(buffer.Count, Is.EqualTo(count), "A refused growth appends no block.");
				Assert.That(paged.Pages.Count, Is.EqualTo(2));
			}
		}
	}

	[Test]
	public void ARefusedUpdateLeavesTheBackingStreamWhole() {
		// A refused update that lost count of page 1 made disposal truncate the stream to the bytes still counted
		using var stream = new MemoryStream();
		var original = Enumerable.Range(0, 20).Select(value => (byte)value).ToArray();
		using (var buffer = new MemoryPagedBuffer(stream, 8, 8)) {
			buffer.AddRange(original.AsSpan());
			using (buffer.EnterReadOnlySpanScope(0, 4))
				Assert.That(() => buffer.UpdateRange(8, new byte[] { 1 }.AsSpan()), Throws.InvalidOperationException);
		}
		Assert.That(stream.ToArray(), Is.EqualTo(original));
	}

	[Test]
	public void DisposingAViewTwiceOrThroughACopyReleasesItOnce([Values] StorageType storage, [Values] bool throughCopy) {
		// Three views share page 0 of a one-page cache, and a writable and a read-only one are each disposed twice
		using var cleanup = CreateBuffer(storage, 8, 8, out var buffer);
		buffer.AddRange(new byte[20].AsSpan());
		var writable = buffer.EnterSpanScope(0, 4);
		var writableCopy = writable;
		var readOnly = buffer.EnterReadOnlySpanScope(2, 4);
		var readOnlyCopy = readOnly;
		var last = buffer.EnterReadOnlySpanScope(4, 4);
		writable.Dispose();
		readOnly.Dispose();
		if (throughCopy) {
			writableCopy.Dispose();
			readOnlyCopy.Dispose();
		} else {
			writable.Dispose();
			readOnly.Dispose();
		}

		// The last view still holds its bytes in place and its page pinned
		try {
			Assert.That(() => buffer.Clear(), Throws.InvalidOperationException);
			if (buffer is IMemoryPagedBuffer)
				Assert.That(() => buffer.ReadRange(8, 1).ToArray(), Throws.InvalidOperationException);
		} finally {
			last.Dispose();
		}
		Assert.That(() => buffer.Clear(), Throws.Nothing);
	}

	[Test]
	public void APinOnARemovedPageTakesNoRoom() {
		// A page scope outlives its page, which clearing the buffer removes from the one-page cache
		using var buffer = new MemoryPagedBuffer(8, 8);
		buffer.AddRange(new byte[4].AsSpan());
		using (buffer.EnterOpenPageScope(buffer.Pages[0])) {
			buffer.Clear();
			buffer.AddRange(Enumerable.Range(0, 20).Select(value => (byte)value).ToArray().AsSpan());
			Assert.That(buffer.Count, Is.EqualTo(20));
		}
		Assert.That(buffer.ToArray(), Is.EqualTo(Enumerable.Range(0, 20).Select(value => (byte)value).ToArray()));
	}

	[Test]
	public void AReadOnlyViewRaisesReadEventsAndChangesNothing([ValueSource(nameof(PagedStorage))] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 32, out var buffer);
		var paged = (IMemoryPagedBuffer)buffer;
		buffer.AddRange(new byte[20].AsSpan());
		paged.Save();
		using var enumerator = buffer.GetEnumerator();
		Assert.That(enumerator.MoveNext(), Is.True);
		var events = RecordPageEvents(paged);
		using (var view = buffer.EnterReadOnlySpanScope(8, 4))
			Assert.That(view.Span.ToArray(), Is.All.Zero);
		Assert.That(events, Is.EqualTo(new[] { "accessing 1", "reading 1", "read 1", "accessed 1" }));
		Assert.That(paged.Pages[1].Dirty, Is.False);
		Assert.That(enumerator.MoveNext(), Is.True, "A read-only view must leave the version alone.");
	}

	[Test]
	public void AWritableViewRaisesWriteEventsAndMarksItsPageDirty([ValueSource(nameof(PagedStorage))] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 32, out var buffer);
		var paged = (IMemoryPagedBuffer)buffer;
		buffer.AddRange(new byte[20].AsSpan());
		paged.Save();
		var events = RecordPageEvents(paged);
		using (var view = buffer.EnterSpanScope(8, 4)) {
			Assert.That(events, Is.EqualTo(new[] { "accessing 1", "writing 1" }));
			Assert.That(paged.Pages[1].Dirty, Is.True);
			view.Span[0] = 1;
		}
		Assert.That(events, Is.EqualTo(new[] { "accessing 1", "writing 1", "write 1", "accessed 1" }));
	}

	[Test]
	public void AWritableViewInvalidatesEnumerators([Values] StorageType storage) {
		using var cleanup = CreateBuffer(storage, 8, 32, out var buffer);
		buffer.AddRange(new byte[20].AsSpan());
		using var startedBeforeView = buffer.GetEnumerator();
		Assert.That(startedBeforeView.MoveNext(), Is.True);

		// Writes through a view can come at any moment while it is open, so opening it already ends earlier enumerations
		IEnumerator<byte> startedDuringView;
		using (var view = buffer.EnterSpanScope(8, 4)) {
			Assert.That(() => startedBeforeView.MoveNext(), Throws.InvalidOperationException);
			startedDuringView = buffer.GetEnumerator();
			Assert.That(startedDuringView.MoveNext(), Is.True);
			view.Span[1] = 2;
		}

		// An enumerator started while the view is open has not seen the writes that closing the view reports
		using (startedDuringView)
			Assert.That(() => startedDuringView.MoveNext(), Throws.InvalidOperationException);
	}

	[Test]
	public void AMerkleRootCoversWritesThroughAView() {
		using var viewed = new MerklePagedBuffer(new MemoryPagedBuffer(8, 64), CHF.SHA2_256);
		using var updated = new MerklePagedBuffer(new MemoryPagedBuffer(8, 64), CHF.SHA2_256);
		viewed.AddRange(new byte[20].AsSpan());
		updated.AddRange(new byte[20].AsSpan());
		using (var view = viewed.EnterSpanScope(9, 3)) {
			view.Span.Fill(7);
			Assert.That(viewed.MerkleTree.Root, Is.Not.Null);
			view.Span[0] = 8;
		}
		updated.UpdateRange(9, new byte[] { 8, 7, 7 }.AsSpan());
		Assert.That(viewed.MerkleTree.Root, Is.EqualTo(updated.MerkleTree.Root), "A root computed while the view was open must be computed again.");
	}

	[Test]
	public void AWriteThroughAViewMarksTheFileTransactionChanged() {
		var directory = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(directory);
		var fileName = Path.Combine(directory, "data.bin");
		File.WriteAllBytes(fileName, new byte[20]);
		using var transaction = new FileTransaction(Path.Combine(directory, "transaction.txn"), directory);
		var buffer = transaction.EnlistFile(fileName, 8, 32);
		Assert.That(transaction.Status, Is.EqualTo(FileTransactionState.Unchanged));
		using (var view = buffer.EnterSpanScope(8, 4))
			view.Span[0] = 1;
		Assert.That(transaction.Status, Is.EqualTo(FileTransactionState.HasChanges));
	}

	[Test]
	public void MemoryBufferCountChangesThrowWhileAViewIsOpen([Values] CountChange change, [Values] bool writable) {
		var buffer = new MemoryBuffer(0, 1);
		buffer.AddRange(Enumerable.Range(0, 10).Select(value => (byte)value).ToArray().AsSpan());
		using (buffer.EnterSpanScope(3, 0))
			ChangeCount(buffer, CountChange.Add);
		buffer.RemoveAt(10);
		using (var view = writable ? new ReadOnlyViewOwner(buffer.EnterSpanScope(2, 4)) : new ReadOnlyViewOwner(buffer.EnterReadOnlySpanScope(2, 4))) {
			Assert.That(() => ChangeCount(buffer, change), Throws.InvalidOperationException);
			buffer.UpdateRange(3, new byte[] { 99 }.AsSpan());
			buffer[4] = 98;
			Assert.That(view.Bytes, Is.EqualTo(new byte[] { 2, 99, 98, 5 }));
		}
		Assert.That(() => ChangeCount(buffer, change), Throws.Nothing);
	}

	[Test]
	public void BuffersWithoutMemoryRejectViews([Values] bool streamMapped) {
		using var stream = new MemoryStream();
		IBuffer buffer = streamMapped ? new StreamMappedBuffer(stream) : new BufferAdapter();
		buffer.AddRange(new byte[4].AsSpan());
		Assert.That(() => buffer.EnterSpanScope(0, 2), Throws.TypeOf<NotSupportedException>());
		Assert.That(() => buffer.EnterReadOnlySpanScope(0, 2), Throws.TypeOf<NotSupportedException>());
	}

	[Test]
	public void DecoratorsForwardViewsToTheDecoratedBuffer([Values] bool paged) {
		var inner = paged ? (IBuffer)new MemoryPagedBuffer(8, 32) : new MemoryBuffer();
		using var cleanup = inner as IDisposable ?? Disposables.None;
		IBuffer decorator = paged ? new ForwardingPagedBufferDecorator((IMemoryPagedBuffer)inner) : new ForwardingBufferDecorator(inner);
		decorator.AddRange(new byte[4].AsSpan());
		using (var view = decorator.EnterSpanScope(1, 2))
			view.Span.Fill(3);
		Assert.That(inner.ReadRange(0, 4).ToArray(), Is.EqualTo(new byte[] { 0, 3, 3, 0 }));
		using (var view = decorator.EnterReadOnlySpanScope(1, 2)) {
			Assert.That(view.Span.ToArray(), Is.EqualTo(new byte[] { 3, 3 }));
			Assert.That(() => inner.Clear(), Throws.InvalidOperationException, "The decorated buffer must own the view.");
		}
	}

	[Test]
	public void CustomViewsRunTheirCleanupWhenDisposed() {
		var closed = 0;
		var bytes = new byte[] { 1, 2, 3 };
		var view = new BufferSpanScope(bytes, () => closed++);
		view.Span[0] = 9;
		Assert.That(view.DisposeAsync().IsCompletedSuccessfully, Is.True);
		Assert.That(bytes[0], Is.EqualTo(9));
		Assert.That(closed, Is.EqualTo(1));
		var readOnlyView = new ReadOnlyBufferSpanScope(bytes, () => closed++);
		Assert.That(readOnlyView.Span.ToArray(), Is.EqualTo(new byte[] { 9, 2, 3 }));
		readOnlyView.Dispose();
		Assert.That(closed, Is.EqualTo(2));
		Assert.That(() => new BufferSpanScope(bytes, null), Throws.ArgumentNullException);
		Assert.That(() => new ReadOnlyBufferSpanScope(bytes, null), Throws.ArgumentNullException);
		Assert.That(default(BufferSpanScope).Span.IsEmpty, Is.True);
		Assert.That(default(ReadOnlyBufferSpanScope).Span.IsEmpty, Is.True);
		default(BufferSpanScope).Dispose();
		default(ReadOnlyBufferSpanScope).Dispose();
	}

	private static void ChangeLayout(IBuffer buffer, LayoutChange change) {
		switch (change) {
			case LayoutChange.Flush:
				((IMemoryPagedBuffer)buffer).Flush();
				break;
			case LayoutChange.Clear:
				buffer.Clear();
				break;
			case LayoutChange.RemoveFromEnd:
				buffer.RemoveRange(buffer.Count - 2, 2);
				break;
			case LayoutChange.RemoveInside:
				buffer.RemoveRange(2, 2);
				break;
			case LayoutChange.InsertInside:
				buffer.InsertRange(2, new byte[] { 1, 2 }.AsSpan());
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(change));
		}
	}

	private static void ChangeCount(MemoryBuffer buffer, CountChange change) {
		switch (change) {
			case CountChange.Add:
				buffer.Add(1);
				break;
			case CountChange.AddRange:
				buffer.AddRange(new byte[] { 1, 2 }.AsSpan());
				break;
			case CountChange.Insert:
				buffer.Insert(1, 1);
				break;
			case CountChange.InsertRange:
				buffer.InsertRange(1, new byte[] { 1, 2 }.AsSpan());
				break;
			case CountChange.RemoveAt:
				buffer.RemoveAt(1);
				break;
			case CountChange.RemoveRange:
				buffer.RemoveRange(1, 2);
				break;
			case CountChange.ExpandBy:
				buffer.ExpandBy(2);
				break;
			case CountChange.WritePastTheEnd:
				buffer.Write(buffer.Count - 1, new byte[] { 1, 2 });
				break;
			case CountChange.Clear:
				buffer.Clear();
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(change));
		}
	}

	private static void EndTransaction(TransactionalFileMappedBuffer buffer, bool commit) {
		if (commit)
			buffer.Commit();
		else
			buffer.Rollback();
	}

	private static string[] ListFilesAndFolders(string directory)
		=> Directory.GetDirectories(directory, "*", SearchOption.AllDirectories)
			.Concat(Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Select(file => $"{file}:{new FileInfo(file).Length}"))
			.Order()
			.ToArray();

	private static List<string> RecordPageEvents(IMemoryPagedBuffer buffer) {
		var events = new List<string>();
		buffer.PageAccessing += (_, page) => events.Add($"accessing {page.Number}");
		buffer.PageReading += (_, page) => events.Add($"reading {page.Number}");
		buffer.PageRead += (_, page) => events.Add($"read {page.Number}");
		buffer.PageWriting += (_, page) => events.Add($"writing {page.Number}");
		buffer.PageWrite += (_, page) => events.Add($"write {page.Number}");
		buffer.PageAccessed += (_, page) => events.Add($"accessed {page.Number}");
		return events;
	}

	internal static IDisposable CreateBuffer(StorageType storage, int pageSize, long maxMemory, out IBuffer buffer) {
		switch (storage) {
			case StorageType.Memory:
				buffer = new MemoryBuffer();
				return Disposables.None;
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

	#region Inner Types

	/// <summary>The buffers that hand out views.</summary>
	public enum StorageType {
		Memory,
		MemoryPaged,
		StreamBacked,
		File,
		Transactional
	}

	/// <summary>Operations that would move or drop the bytes of a paged buffer.</summary>
	public enum LayoutChange {
		Flush,
		Clear,
		RemoveFromEnd,
		RemoveInside,
		InsertInside
	}

	/// <summary>Operations that change a <see cref="MemoryBuffer"/>'s count.</summary>
	public enum CountChange {
		Add,
		AddRange,
		Insert,
		InsertRange,
		RemoveAt,
		RemoveRange,
		ExpandBy,
		WritePastTheEnd,
		Clear
	}

	/// <summary>Holds either kind of view and reads its bytes, so that one test covers both.</summary>
	private readonly struct ReadOnlyViewOwner : IDisposable {
		private readonly BufferSpanScope _writable;
		private readonly ReadOnlyBufferSpanScope _readOnly;
		private readonly bool _isWritable;

		public ReadOnlyViewOwner(BufferSpanScope writable) {
			_writable = writable;
			_readOnly = default;
			_isWritable = true;
		}

		public ReadOnlyViewOwner(ReadOnlyBufferSpanScope readOnly) {
			_writable = default;
			_readOnly = readOnly;
			_isWritable = false;
		}

		public byte[] Bytes => _isWritable ? _writable.Span.ToArray() : _readOnly.Span.ToArray();

		public void Dispose() {
			if (_isWritable)
				_writable.Dispose();
			else
				_readOnly.Dispose();
		}
	}

	/// <summary>A buffer decorator that adds nothing.</summary>
	private sealed class ForwardingBufferDecorator : BufferDecorator<IBuffer> {
		public ForwardingBufferDecorator(IBuffer buffer)
			: base(buffer) {
		}
	}

	/// <summary>A paged buffer decorator that adds nothing.</summary>
	private sealed class ForwardingPagedBufferDecorator : MemoryPagedBufferDecorator {
		public ForwardingPagedBufferDecorator(IMemoryPagedBuffer buffer)
			: base(buffer) {
		}
	}

	#endregion
}
