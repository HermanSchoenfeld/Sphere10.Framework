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

namespace Sphere10.Framework;

/// <summary>
/// A collection of bytes that is mapped over a file and accessed via intelligent memory-mapped paging and mutated
/// in an ACID transactional manner.
/// <remarks>
/// By varying the pageSize and in inMemoryPages arguments the performance of this list can by tuned to meet the specific use case.
/// In cases where appending is more demanded, the page sizes should be larger so they are swapped less often.
/// In cases where random accessing the list, the page sizes should be smaller so they can be loaded faster.
/// In general, the more pages allowed in memory the less frequently they will be swapped to streams.
/// </remarks>
/// </summary>
public sealed class TransactionalFileMappedBuffer : TransactionalFileMappedListBase<byte>, IMemoryPagedBuffer {
	private readonly IPagedListDelegate<byte> _friend;

	public TransactionalFileMappedBuffer(TransactionalFileDescriptor fileDescriptor, FileAccessMode accessMode = FileAccessMode.Default)
		: base(fileDescriptor, accessMode) {
		_friend = CreateFriendDelegate();
		Pages = InternalPages.AsReadOnly().WithProjection(x => (IBufferPage)x);
	}

	public new IReadOnlyList<IBufferPage> Pages { get; }

	public override TransactionalFileMappedBuffer AsBuffer => this;

	/// <summary>Reads a range through the span helper, as <see cref="MemoryPagedBuffer"/> does.</summary>
	public override IEnumerable<byte> ReadRange(long index, long count) => PagedBufferImplementationHelper.ReadRange(_friend, index, count);

	public ReadOnlySpan<byte> ReadSpan(long index, long count) => PagedBufferImplementationHelper.ReadRange(_friend, index, count);

	public void ReadRange(long index, Span<byte> destination) => PagedBufferImplementationHelper.ReadRange(_friend, index, destination);

	/// <summary>Appends bytes through the span helper, as <see cref="MemoryPagedBuffer"/> does.</summary>
	public override void AddRange(IEnumerable<byte> items)
		=> AddRange((items as byte[] ?? items?.ToArray() ?? throw new ArgumentNullException(nameof(items))).AsSpan());

	public void AddRange(ReadOnlySpan<byte> span) => PagedBufferImplementationHelper.AddRange(this, _friend, span);

	/// <summary>Updates bytes through the span helper, as <see cref="MemoryPagedBuffer"/> does.</summary>
	public override void UpdateRange(long index, IEnumerable<byte> items)
		=> UpdateRange(index, (items as byte[] ?? items?.ToArray() ?? throw new ArgumentNullException(nameof(items))).AsSpan());

	public void UpdateRange(long index, ReadOnlySpan<byte> items) => PagedBufferImplementationHelper.UpdateRange(this, _friend, index, items);

	/// <summary>Inserts bytes through the span helper, so that inserting a single byte also works anywhere.</summary>
	public override void InsertRange(long index, IEnumerable<byte> items)
		=> InsertRange(index, (items as byte[] ?? items?.ToArray() ?? throw new ArgumentNullException(nameof(items))).AsSpan());

	/// <summary>
	/// Inserts bytes anywhere. Inside the buffer, every byte after <paramref name="index"/> moves up one block at a time, so the cost grows with the
	/// bytes after that point and every page from there on gets an uncommitted page file. The move is not atomic, so only a rollback undoes a
	/// failure partway through. It throws while a view is open.
	/// </summary>
	public void InsertRange(long index, ReadOnlySpan<byte> items) => PagedBufferImplementationHelper.InsertRange(this, _friend, index, items);

	/// <summary>
	/// Removes bytes anywhere. Inside the buffer, every byte after the range moves down one block at a time before the end is removed, so the cost
	/// grows with the bytes after the range. The move is not atomic, so only a rollback undoes a failure partway through. It throws while a view
	/// is open.
	/// </summary>
	public override void RemoveRange(long index, long count) {
		PagedBufferImplementationHelper.MoveTailDown(this, _friend, index, count);
		base.RemoveRange(Count - count, count);
	}

	/// <inheritdoc />
	/// <remarks>
	/// The range must lie within one page, and the view pins its page in the cache. Commit, Rollback, Flush, Clear, RemoveRange, inserting inside the
	/// buffer and Dispose throw while a view is open, and so do the Commit and Rollback of a <see cref="FileTransaction"/> that enlists the buffer.
	/// The page's changes become uncommitted data when the page is next saved.
	/// </remarks>
	public BufferSpanScope EnterSpanScope(long index, long count) => PagedBufferImplementationHelper.EnterSpanScope(this, _friend, index, count);

	/// <inheritdoc />
	/// <remarks>The rules of <see cref="EnterSpanScope"/> apply, except that the view leaves the page's dirty flag alone.</remarks>
	public ReadOnlyBufferSpanScope EnterReadOnlySpanScope(long index, long count) => PagedBufferImplementationHelper.EnterReadOnlySpanScope(this, _friend, index, count);

	public void ExpandTo(long totalBytes) => PagedBufferImplementationHelper.ExpandTo(this, _friend, Count, totalBytes);

	public void ExpandBy(long newBytes) => PagedBufferImplementationHelper.ExpandBy(this, _friend, newBytes);

	protected override IPage<byte>[] LoadPages() {
		var lowestDeletedPageNumber = PageMarkerRepo.LowestDeletedPageNumber ?? int.MaxValue;
		var highestChangedPageNumber = PageMarkerRepo.HighestChangedPageNumber ?? int.MinValue;
		var committedPageCount = GetCommittedPageCount();
		var logicalPageCount = Math.Min(lowestDeletedPageNumber, Math.Max(highestChangedPageNumber + 1, committedPageCount));
		var lastLogicalPageNumber = logicalPageCount - 1;

		if (lastLogicalPageNumber < 0)
			return Array.Empty<IPage<byte>>();

		var lastPageLength = 0L;
		if (PageMarkerRepo.Contains(PageMarkerType.UncommittedPage, lastLogicalPageNumber)) {
			lastPageLength = Tools.FileSystem.GetFileSize(PageMarkerRepo.GetMarkerFilename(lastLogicalPageNumber, PageMarkerType.UncommittedPage));
		} else if (lastLogicalPageNumber < committedPageCount - 1) {
			// The pages after it were removed and it is unchanged, so it is a whole page of the file and not the file's own, possibly partial, last page
			lastPageLength = PageSize;
		} else {
			var remainder = Stream.Length % PageSize;
			lastPageLength = remainder == 0 ? PageSize : remainder;
		}

		var logicalFileLength = (logicalPageCount - 1) * PageSize + lastPageLength;
		if (logicalFileLength == 0)
			return Array.Empty<IPage<byte>>();

		return
			Tools.Collection
				.RangeL(0, logicalPageCount - 1)
				.Select((x, i) =>
					new PageImpl(Stream, PageMarkerRepo.GetMarkerFilename(i, PageMarkerType.UncommittedPage), i, PageSize) {
						Number = i,
						StartPosition = i * sizeof(byte) * PageSize,
						StartIndex = i * PageSize,
						EndIndex = (i + 1) * PageSize - 1,
						EndPosition = (i + 1) * sizeof(byte) * PageSize - 1,
						Count = PageSize,
						Size = PageSize,
						State = PageState.Unloaded,
					}
				).Concat(
					// Last page
					new PageImpl(Stream, PageMarkerRepo.GetMarkerFilename(logicalPageCount - 1, PageMarkerType.UncommittedPage), logicalPageCount - 1, PageSize) {
						Number = logicalPageCount - 1,
						StartPosition = (logicalPageCount - 1) * sizeof(byte) * PageSize,
						StartIndex = (logicalPageCount - 1) * PageSize,
						EndIndex = logicalFileLength - 1,
						EndPosition = logicalFileLength - 1,
						Count = lastPageLength,
						Size = lastPageLength,
						State = PageState.Unloaded,
					}
				)
				.Cast<IPage<byte>>()
				.ToArray();
	}

	protected override long GetCommittedPageCount() => (int)Math.Ceiling(Stream.Length / (double)PageSize);

	protected override IPage<byte> NewPageInstance(long pageNumber) {
		return new PageImpl(
			Stream,
			PageMarkerRepo.GetMarkerFilename(pageNumber, PageMarkerType.UncommittedPage),
			pageNumber,
			PageSize
		);
	}


	private class PageImpl : TransactionalFilePageBase<byte>, IBufferPage, IBufferPageReader {

		public PageImpl(FileStream stream, string uncommittedPageFileName, long pageNumber, long pageSize)
			: base(stream, new ConstantLengthItemSizer<byte>(sizeof(byte), false), uncommittedPageFileName, pageNumber, pageSize, new MemoryBuffer(0, pageSize, pageSize)) {
		}

		public override void Dispose() {
			MemoryStore.Clear();
			base.Dispose();
		}

		public ReadOnlySpan<byte> ReadSpan(long index, long count)
			=> PagedBufferImplementationHelper.ReadPageSpan(this, (MemoryBuffer)MemoryStore, index, count);

		void IBufferPageReader.ReadRange(long index, Span<byte> destination) {
			CheckPageState(PageState.Loaded);
			CheckRange(index, destination.Length);
			((MemoryBuffer)MemoryStore).ReadRange(index - StartIndex, destination);
		}

		public bool AppendSpan(ReadOnlySpan<byte> items, out ReadOnlySpan<byte> overflow)
			=> PagedBufferImplementationHelper.AppendPageSpan(this, MemoryStore as MemoryBuffer, items, out overflow);

		public void UpdateSpan(long index, ReadOnlySpan<byte> items) =>
			PagedBufferImplementationHelper.UpdatePageSpan(this, MemoryStore as MemoryBuffer, index, items);

		protected override void SaveInternal(IExtendedList<byte> memoryPage, Stream stream) {
			var memBuff = (MemoryBuffer)memoryPage;
			if (stream.Length != memBuff.Count)
				stream.SetLength(memBuff.Count); // eliminate unused space in fiel
			stream.Write(memBuff.AsSpan());
		}

		protected override void LoadInternal(Stream stream, IExtendedList<byte> memoryPage) {
			// Use byte streaming for perf
			var memBuff = (MemoryBuffer)memoryPage;
			try {
				memBuff.ExpandTo((int)stream.Length);
				stream.ReadExactly(memBuff.AsSpan());
			} catch {
				ResetFailedLoad();
				throw;
			}
		}

		protected override Stream OpenReadStream() {
			try {
				return base.OpenReadStream();
			} catch {
				ResetFailedLoad();
				throw;
			}
		}

		private void ResetFailedLoad() {
			MemoryStore.Clear();
			State = PageState.Unloaded;
		}

	}
}

