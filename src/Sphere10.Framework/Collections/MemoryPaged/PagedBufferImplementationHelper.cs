// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;

namespace Sphere10.Framework;

/// <summary>
/// A re-implementation of <see cref="PagedListBase{TItem}"/> methods optimized for spans and used by <see cref="IBuffer"/> implementations.
/// </summary>
/// <remarks>
/// PagedBuffer span operations implemented in a not-so-great way. Relying on page operations to do the bulk insertions.
/// A view refers to one page's bytes in place and pins that page until it closes. Inserting or removing inside the buffer shifts every byte after
/// that point, one block at a time.
/// </remarks>
internal static class PagedBufferImplementationHelper {
	// Appended by expansion and never written to.
	private static readonly byte[] ZeroBlock = new byte[64 * 1024];

	public static byte[] ReadRange(IPagedListDelegate<byte> source, long index, long count) {
		source.CheckRequiresLoad();
		source.NotifyAccessing();
		source.CheckRange(index, count, false);
		var length = Tools.Collection.CheckNotImplemented64bitAddressingLength(count);
		var result = length == 0 ? Array.Empty<byte>() : new byte[length];
		ReadRangeInternal(source, index, result);
		source.NotifyAccessed();
		return result;
	}

	public static void ReadRange(IPagedListDelegate<byte> source, long index, Span<byte> destination) {
		source.CheckRequiresLoad();
		source.NotifyAccessing();
		CheckReadRange(source, index, destination.Length);
		ReadRangeInternal(source, index, destination);
		source.NotifyAccessed();
	}

	/// <summary>
	/// Appends bytes, filling the last page before creating more. When the append overflows the last page and pinned pages leave the cache no
	/// room for another, it throws before writing anything.
	/// </summary>
	public static void AddRange(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, ReadOnlySpan<byte> span) {
		if (span.IsEmpty)
			return;
		source.CheckRequiresLoad();
		source.NotifyAccessing();
		var pages = source.InternalPages();
		var last = pages.Count > 0 ? pages[pages.Count - 1] : null;
		CheckRoomToAppend(owner, last, span.Length);

		// Each page's growth joins the count once the page is open, so a page that fails to open leaves the count alone
		var page = last ?? source.CreateNextPage();
		var bufferPage = (IBufferPage)page;
		source.NotifyPageAccessing(page);
		var fittedCompletely = false;
		while (!fittedCompletely) {
			using (source.EnterOpenPageScope(page)) {
				source.NotifyPageWriting(page);
				source.UpdateVersion();
				var countBefore = bufferPage.Count;
				try {
					fittedCompletely = bufferPage.AppendSpan(span, out span);
				} finally {
					source.IncCount(bufferPage.Count - countBefore);
				}
				source.NotifyPageWrite(page);
			}
			source.NotifyPageAccessed(page);
			if (!fittedCompletely) {
				page = source.CreateNextPage();
				bufferPage = (IBufferPage)page;
			}
		}
		source.NotifyAccessed();
	}

	/// <summary>
	/// Overwrites bytes in place. When the update must load a page and pinned pages leave the cache no room, it throws before writing anything.
	/// </summary>
	public static void UpdateRange(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, long index, ReadOnlySpan<byte> items) {
		source.CheckRange(index, items.Length, false);
		source.CheckRequiresLoad();
		source.NotifyAccessing();

		if (items.Length == 0)
			return;

		// Views pin their pages, so an update that must load a page checks the cache has room before it writes
		var segments = source.GetPageSegments(index, items.Length);
		if (segments.Exists(segment => segment.Item1.State != PageState.Loaded))
			owner.CheckRoomToFetchAPage();

		// A page's change joins the count once the page is open, so a page that fails to open leaves the count alone
		foreach (var pageSegment in segments) {
			var page = pageSegment.Item1;
			var bufferPage = (IBufferPage)page;
			var pageStartIx = pageSegment.Item2;
			var pageCount = pageSegment.Item3;
			// Absolute indexes are 64-bit; only the offset within the update span must fit an int.
			var pageSpan = items.Slice((int)(pageStartIx - index), (int)pageCount);
			using (source.EnterOpenPageScope(page)) {
				source.NotifyPageAccessing(page);
				source.NotifyPageWriting(page);
				source.UpdateVersion();
				var countBefore = bufferPage.Count;
				try {
					bufferPage.UpdateSpan(pageStartIx, pageSpan);
				} finally {
					source.IncCount(bufferPage.Count - countBefore);
				}
				source.NotifyPageWrite(page);
			}
			source.NotifyPageAccessed(page);
		}
		source.NotifyAccessed();
	}

	/// <summary>
	/// Inserts bytes anywhere. Inside the buffer, every byte after <paramref name="index"/> moves up one block at a time, so the cost grows with the
	/// bytes after that point, every page from there on becomes dirty, and the move is not atomic.
	/// </summary>
	public static void InsertRange(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, long index, ReadOnlySpan<byte> items) {
		source.CheckRequiresLoad();
		var count = owner.Count;
		Guard.CheckIndex(index, 0, count, true);
		if (items.IsEmpty)
			return;
		if (index == count) {
			AddRange(owner, source, items);
			return;
		}
		owner.CheckNoOpenViews();
		owner.OnMovingItems();

		// A span over a page's bytes would change as those bytes move, so insert from a copy of it
		if (!OverlapsPageBytes(source, items)) {
			InsertInside(owner, source, count, index, items);
			return;
		}
		using var copy = Tools.Scope.EnterBorrowArrayScope(items.Length);
		items.CopyTo(copy.Span);
		InsertInside(owner, source, count, index, copy.Span);
	}

	/// <summary>
	/// Moves the bytes after a range down over it, so that removing the range only takes bytes from the end. The cost grows with the bytes after
	/// the range, every page from the range on becomes dirty, and the move is not atomic.
	/// </summary>
	public static void MoveTailDown(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, long index, long count) {
		source.CheckRequiresLoad();
		source.CheckRange(index, count, false);
		var tailIndex = index + count;
		var tailLength = owner.Count - tailIndex;
		if (count == 0 || tailLength == 0)
			return;
		owner.CheckNoOpenViews();
		owner.OnMovingItems();
		ShiftRange(owner, source, tailIndex, tailLength, index);
	}

	/// <summary>Opens a writable view of a range within one page. The page stays pinned and dirty until the view closes.</summary>
	public static BufferSpanScope EnterSpanScope(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, long index, long count) {
		var page = PinViewPage(source, index, count, out var pin, out var memory);
		if (page is null)
			return default;
		try {
			source.NotifyPageWriting(page);
			source.UpdateVersion();
			page.Dirty = true;
		} catch {
			pin.Dispose();
			throw;
		}
		owner.OpenViews++;
		return new BufferSpanScope(owner, source, page, pin, memory);
	}

	/// <summary>Opens a read-only view of a range within one page. The page stays pinned until the view closes.</summary>
	public static ReadOnlyBufferSpanScope EnterReadOnlySpanScope(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, long index, long count) {
		var page = PinViewPage(source, index, count, out var pin, out var memory);
		if (page is null)
			return default;
		try {
			source.NotifyPageReading(page);
		} catch {
			pin.Dispose();
			throw;
		}
		owner.OpenViews++;
		return new ReadOnlyBufferSpanScope(owner, source, page, pin, memory);
	}

	/// <summary>Closes a view that <see cref="EnterSpanScope"/> or <see cref="EnterReadOnlySpanScope"/> opened, releasing its page even when a listener throws.</summary>
	public static void CloseView(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, IPage<byte> page, PageScope<byte> pin, bool writable) {
		try {
			if (writable) {
				// A save while the view was open cleared the flag, so mark the page again for the writes made since
				page.Dirty = true;
				source.UpdateVersion();
				source.NotifyPageWrite(page);
			} else
				source.NotifyPageRead(page);
		} finally {
			pin.Dispose();
			owner.OpenViews--;
		}
		source.NotifyPageAccessed(page);
		source.NotifyAccessed();
	}

	public static void ExpandTo(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, long count, long totalBytes) {
		Guard.ArgumentInRange(totalBytes, count, long.MaxValue, nameof(totalBytes), "A buffer cannot be expanded to fewer bytes than it holds.");
		ExpandBy(owner, source, totalBytes - count);
	}

	/// <summary>
	/// Appends zero bytes, one bounded block at a time. When the growth overflows the last page and pinned pages leave the cache no room for another, it
	/// throws before appending any block.
	/// </summary>
	public static void ExpandBy(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, long newBytes) {
		Guard.ArgumentNotNegative(newBytes, nameof(newBytes));
		if (newBytes == 0)
			return;
		source.CheckRequiresLoad();
		var pages = source.InternalPages();
		CheckRoomToAppend(owner, pages.Count > 0 ? pages[pages.Count - 1] : null, newBytes);
		while (newBytes > 0) {
			var block = (int)Math.Min(newBytes, ZeroBlock.Length);
			AddRange(owner, source, ZeroBlock.AsSpan(0, block));
			newBytes -= block;
		}
	}


	// Views pin their pages, so an append that overflows the last page checks the cache has room for another before it writes. Pages written meanwhile can be
	// evicted, so room for one page is room for the whole append.
	private static void CheckRoomToAppend(MemoryPagedListBase<byte> owner, IPage<byte> last, long bytes) {
		var room = last is null ? 0 : ((IMemoryPage<byte>)last).MaxSize - last.Size;
		if (bytes > room)
			owner.CheckRoomToFetchAPage();
	}

	public static ReadOnlySpan<byte> ReadPageSpan(MemoryPageBase<byte> page, MemoryBuffer memoryStore, long index, long count) {
		page.CheckPageState(PageState.Loaded);
		page.CheckRange(index, count);
		return memoryStore.ReadSpan(index - page.StartIndex, count);
	}

	public static bool AppendPageSpan(MemoryPageBase<byte> page, MemoryBuffer memoryStore, ReadOnlySpan<byte> items, out ReadOnlySpan<byte> overflow) {
		page.CheckPageState(PageState.Loaded);

		// Nothing to write case
		if (items.Length == 0) {
			overflow = ReadOnlySpan<byte>.Empty;
			return true;
		}

		var remainingPageBytes = page.MaxSize - page.Size;
		var writeSpan = items.Slice(0, (int)Math.Min(remainingPageBytes, items.Length));

		memoryStore.Write(page.Size, writeSpan);

		page.Count += writeSpan.Length;
		page.EndIndex += writeSpan.Length;
		page.Size += writeSpan.Length;

		var totalWriteCount = writeSpan.Length;

		// source.SetCount(source.GetCount() + writeSpan.Length); // When updating a page, the owner objectStream should be aware of acquiring the count

		if (page.Count == 0 && totalWriteCount == 0) // Was unable to write the first element in an empty page, item too large
			throw new InvalidOperationException("Span cannot be fitted onto a page of this collection");
		if (totalWriteCount > 0)
			page.Dirty = true;
		overflow = totalWriteCount < items.Length ? items.Slice(totalWriteCount) : ReadOnlySpan<byte>.Empty;

		Debug.Assert(totalWriteCount <= items.Length);
		return totalWriteCount == items.Length;
	}

	/// <summary>
	/// Overwrites a page's bytes from <paramref name="index"/>, growing the page when the bytes run past its end. The update may start at the end
	/// of the page's bytes but not after it, and must fit in the page.
	/// </summary>
	public static void UpdatePageSpan(MemoryPageBase<byte> page, MemoryBuffer memoryStore, in long index, in ReadOnlySpan<byte> items) {
		page.CheckPageState(PageState.Loaded);
		Guard.ArgumentInRange(index, page.StartIndex, page.StartIndex + page.Count, nameof(index));
		Guard.Ensure(index - page.StartIndex + items.Length <= page.MaxSize, "Update span would not fit on page.");

		// Nothing to write case
		if (items.Length == 0)
			return;

		// The page grows by the bytes written past its end
		var newBytesCount = Math.Max(index - page.StartIndex + items.Length, page.Size) - page.Size;
		memoryStore.Write(index - page.StartIndex, items);

		page.Count += newBytesCount;
		page.EndIndex += newBytesCount;
		page.Size += newBytesCount;
		page.Dirty = true;

		//source.SetCount(source.GetCount() + newBytesCount);  // When updating a page, the owner objectStream should be aware of acquiring the count
	}

	// Appends room at the end, moves the bytes after the index up into it, then writes the new bytes into the gap
	private static void InsertInside(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, long count, long index, ReadOnlySpan<byte> items) {
		ExpandBy(owner, source, items.Length);
		ShiftRange(owner, source, index, count - index, index + items.Length);
		UpdateRange(owner, source, index, items);
	}

	// Whether a span lies over the bytes of a page's store, which moving bytes would change
	private static bool OverlapsPageBytes(IPagedListDelegate<byte> source, ReadOnlySpan<byte> items) {
		foreach (var page in source.InternalPages())
			if (items.Overlaps(((MemoryBuffer)((MemoryPageBase<byte>)page).MemoryStore).AsSpan()))
				return true;
		return false;
	}

	// Copies bytes within the buffer one block at a time, back to front when moving up and front to back when moving down, so that an
	// overlapping move reads every byte before overwriting it
	private static void ShiftRange(MemoryPagedListBase<byte> owner, IPagedListDelegate<byte> source, long from, long length, long to) {
		if (length == 0 || from == to)
			return;
		var blockSize = (int)Math.Min(Sphere10FrameworkDefaults.DefaultBufferOperationBlockSize, length);
		using var scratch = Tools.Scope.EnterBorrowArrayScope(blockSize);
		for (var moved = 0L; moved < length;) {
			var size = (int)Math.Min(blockSize, length - moved);
			var offset = to > from ? length - moved - size : moved;
			var block = scratch.Span.Slice(0, size);
			ReadRangeInternal(source, from + offset, block);
			UpdateRange(owner, source, to + offset, block);
			moved += size;
		}
	}

	// Checks a view's range and pins the page that holds it, or returns null for an empty range
	private static IPage<byte> PinViewPage(IPagedListDelegate<byte> source, long index, long count, out PageScope<byte> pin, out Memory<byte> memory) {
		source.CheckRequiresLoad();
		source.NotifyAccessing();
		CheckReadRange(source, index, count);
		if (count == 0) {
			source.NotifyAccessed();
			pin = default;
			memory = Memory<byte>.Empty;
			return null;
		}

		// A view refers to one page's bytes in place, so it cannot cross into the next page
		var page = source.InternalPages()[(int)source.FindPageContainingIndex(index)];
		if (index + count - 1 > page.EndIndex)
			throw new ArgumentException(
				$"A view must lie within one page, and this range crosses the end of page {page.Number}. Use ReadRange or UpdateRange to copy it.",
				nameof(count)
			);
		source.NotifyPageAccessing(page);
		pin = source.EnterOpenPageScope(page);
		try {
			memory = ((MemoryBuffer)((MemoryPageBase<byte>)page).MemoryStore).AsMemory(index - page.StartIndex, count);
		} catch {
			pin.Dispose();
			throw;
		}
		return page;
	}

	private static void CheckReadRange(IPagedListDelegate<byte> source, long index, long count) {
		if (count == 0 && source.InternalPages().Count == 0)
			Guard.ArgumentEquals(index, 0L, nameof(index));
		else
			source.CheckRange(index, count, false);
	}

	private static void ReadRangeInternal(IPagedListDelegate<byte> source, long index, Span<byte> destination) {
		var destinationOffset = 0;
		foreach (var pageSegment in source.GetPageSegments(index, destination.Length)) {
			var page = (IBufferPage)pageSegment.Item1;
			var pageStartIndex = pageSegment.Item2;
			var pageItemCount = pageSegment.Item3;
			source.NotifyPageAccessing(page);
			using (source.EnterOpenPageScope(page)) {
				source.NotifyPageReading(page);
				if (page is IBufferPageReader reader) {
					var count = Tools.Collection.CheckNotImplemented64bitAddressingLength(pageItemCount);
					reader.ReadRange(pageStartIndex, destination.Slice(destinationOffset, count));
					destinationOffset += count;
				} else {
					var pageSpan = page.ReadSpan(pageStartIndex, pageItemCount);
					pageSpan.CopyTo(destination.Slice(destinationOffset, pageSpan.Length));
					destinationOffset += pageSpan.Length;
				}
				source.NotifyPageRead(page);
			}
			source.NotifyPageAccessed(page);
		}
	}

}

