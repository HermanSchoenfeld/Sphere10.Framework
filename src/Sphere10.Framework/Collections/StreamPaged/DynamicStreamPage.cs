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
/// A page of data stored on a stream whose items are dynamically sized. The page header thus stores the item sizes.
/// </summary>
/// <remarks>
/// Page Header Format
/// ===================
///	Count (UINT64)
///	MaxItems (UINT64)
/// PreviousPageOffset (UINT64)
/// NextPageOffset (UINT64)
///	Object 0 Size (UINT64)
///	Object 1 Size
///	...
///	Object MaxItems - 1 Size
///
/// The page keeps the stream position of each item in memory, so a read seeks straight to its item and reads may nest.
/// </remarks>
internal class DynamicStreamPage<TItem> : StreamPageBase<TItem> {
	/// <summary>Where the first page begins, straight after the list header.</summary>
	internal const int Page0Offset = 256;

	private const int CountFieldSize = sizeof(ulong);
	private const int MaxItemsFieldSize = sizeof(ulong);
	private const int PreviousPageOffsetFieldSize = sizeof(ulong);
	private const int NextPageOffsetFieldSize = sizeof(ulong);
	private const int ObjectSizeFieldSize = sizeof(ulong);

	private const int CountFieldOffset = 0;
	private const int MaxItemsFieldOffset = CountFieldOffset + CountFieldSize;
	private const int PreviousPageOffsetFieldOffset = MaxItemsFieldOffset + MaxItemsFieldSize;
	private const int NextPageOffsetFieldOffset = PreviousPageOffsetFieldOffset + PreviousPageOffsetFieldSize;
	private const int Object0SizeFieldOffset = NextPageOffsetFieldOffset + NextPageOffsetFieldSize;

	// Detects a change during enumeration. A page is not synchronized, like the list that owns it.
	private int _version;
	private readonly StreamPagedList<TItem> _parent;
	// Item i spans [_itemOffsets[i], _itemOffsets[i + 1]), so the entries up to Count are valid and the one at Count is where the items end
	private readonly long[] _itemOffsets;
	private long _nextPagePosition;

	public DynamicStreamPage(StreamPagedList<TItem> parent)
		: this(Page0Offset, Page0Offset, parent) {
	}

	public DynamicStreamPage(DynamicStreamPage<TItem> previousPage)
		: this(previousPage.StartPosition, previousPage.NextPagePosition, previousPage._parent) {
	}

	/// <summary>Reads the page stored at <paramref name="startPosition"/>, or writes an empty one there when the stream ends at it.</summary>
	private DynamicStreamPage(long previousPagePosition, long startPosition, StreamPagedList<TItem> parent)
		: base(parent) {
		// A page begins between the first page's position and the end of the stream, and it is always loaded
		Guard.ArgumentNotNull(parent, nameof(parent));
		Guard.ArgumentNotNull(parent.Stream, nameof(parent.Stream));
		Guard.ArgumentInRange(startPosition, Page0Offset, parent.Stream.Length, nameof(startPosition));
		Guard.ArgumentInRange(previousPagePosition, Page0Offset, startPosition, nameof(previousPagePosition));
		_version = 0;
		_parent = parent;
		StartPosition = startPosition;
		State = PageState.Loaded;

		// Read the page when the stream holds it, otherwise write an empty one
		if (startPosition < parent.Stream.Length) {
			// CASE: Page already exists in the stream, so read its header (fields, not properties, so the values just read are not written back)
			Stream.Seek(startPosition, SeekOrigin.Begin);
			base.Count = checked((long)Reader.ReadUInt64());
			MaxItems = checked((long)Reader.ReadUInt64());
			PreviousPagePosition = checked((long)Reader.ReadUInt64());
			_ = Reader.ReadUInt64();
			if (base.Count > MaxItems)
				throw new InvalidDataFormatException($"Page at position {startPosition} holds {base.Count} items but has room for {MaxItems}");

			// Item positions follow from the sizes, and so does where the next page begins, which older builds left stale after removing items
			_itemOffsets = new long[Tools.Collection.CheckNotImplemented64bitAddressingLength(MaxItems + 1)];
			_itemOffsets[0] = GetItem0DataOffset();
			for (var i = 0; i < base.Count; i++)
				_itemOffsets[i + 1] = _itemOffsets[i] + checked((long)Reader.ReadUInt64());
			_nextPagePosition = _itemOffsets[base.Count];
			base.Size = _nextPagePosition - _itemOffsets[0];
		} else {
			// CASE: Page begins at the end of the stream as it is newly appended, so write an empty header whose next page begins straight after it
			Guard.ArgumentInRange(parent.PageSize, 1, long.MaxValue, nameof(parent.PageSize));
			MaxItems = parent.PageSize;
			PreviousPagePosition = previousPagePosition;
			_itemOffsets = new long[Tools.Collection.CheckNotImplemented64bitAddressingLength(MaxItems + 1)];
			_itemOffsets[0] = GetItem0DataOffset();
			_nextPagePosition = _itemOffsets[0];
			Stream.Seek(startPosition, SeekOrigin.Begin);
			Writer.Write(0UL);
			Writer.Write((ulong)MaxItems);
			Writer.Write((ulong)PreviousPagePosition);
			Writer.Write((ulong)_nextPagePosition);
			for (var i = 0L; i < MaxItems; i++)
				Writer.Write(0UL);
		}
	}

	public override long Count {
		get => base.Count;
		set {
			Guard.ArgumentInRange(value, 0, long.MaxValue, "Value");
			base.Count = value;
			Stream.Seek(StartPosition + CountFieldOffset, SeekOrigin.Begin);
			Writer.Write((ulong)value);
		}
	}

	/// <summary>The number of items the page has room for, fixed when the page is created.</summary>
	public long MaxItems { get; }

	/// <summary>Where the previous page begins; the first page names its own position.</summary>
	public long PreviousPagePosition { get; }

	/// <summary>Where the next page begins, straight after this page's items.</summary>
	public long NextPagePosition {
		get => _nextPagePosition;
		private set {
			// The header keeps a copy for the page that follows
			Guard.ArgumentInRange(value, 0, long.MaxValue, "Value");
			_nextPagePosition = value;
			Stream.Seek(StartPosition + NextPageOffsetFieldOffset, SeekOrigin.Begin);
			Writer.Write((ulong)value);
		}
	}

	public override IEnumerator<TItem> GetEnumerator() {
		CheckPageState(PageState.Loaded);
		var currentVersion = _version;

		// The enumeration fails once the page changes
		void CheckVersion() {
			if (currentVersion != _version)
				throw new InvalidOperationException("Page was changed during enumeration");
		}

		return ReadInternal(StartIndex, Count).GetEnumerator().OnMoveNext(CheckVersion);
	}

	/// <summary>Reads bytes of the item at list index <paramref name="itemIndex"/>, as many as the item's size unless <paramref name="byteLength"/> is given.</summary>
	public override long ReadItemBytes(long itemIndex, long byteOffset, long? byteLength, out byte[] result) {
		// Item positions are kept per page, so the list index becomes a page index
		itemIndex -= StartIndex;
		byteLength ??= _itemOffsets[itemIndex + 1] - _itemOffsets[itemIndex];
		Stream.Seek(_itemOffsets[itemIndex] + byteOffset, SeekOrigin.Begin);
		result = Reader.ReadBytes(byteLength.Value);
		return result.Length;
	}

	/// <summary>Overwrites bytes of the item at list index <paramref name="itemIndex"/> in place.</summary>
	public override void WriteItemBytes(long itemIndex, long byteOffset, ReadOnlySpan<byte> bytes) {
		// Item positions are kept per page, so the list index becomes a page index
		itemIndex -= StartIndex;
		Stream.Seek(_itemOffsets[itemIndex] + byteOffset, SeekOrigin.Begin);
		Writer.Write(bytes);
		// TODO: check doesn't overwrite other item
	}

	/// <summary>Reads bytes of the item at list index <paramref name="itemIndex"/> into <paramref name="destination"/>.</summary>
	public override int ReadItemBytes(long itemIndex, long byteOffset, Span<byte> destination) {
		// Item positions are kept per page, so the list index becomes a page index
		itemIndex -= StartIndex;
		Stream.Seek(_itemOffsets[itemIndex] + byteOffset, SeekOrigin.Begin);
		return ReadBytes(destination);
	}

	/// <summary>Reads <paramref name="count"/> items from list index <paramref name="index"/>, seeking each since a nested read may move the stream.</summary>
	protected override IEnumerable<TItem> ReadInternal(long index, long count) {
		// Transform list index into page index
		CheckPageState(PageState.Loaded);
		index -= StartIndex;
		for (var i = index; i < index + count; i++) {
			Stream.Seek(_itemOffsets[i], SeekOrigin.Begin);
			yield return Serializer.Deserialize(Reader);
		}
	}

	protected override long AppendInternal(TItem[] items, out long newItemsSize) {
		CheckPageState(PageState.Loaded);
		var itemsToAdd = Math.Min(items.Length, MaxItems - Count);

		// Page full case
		if (itemsToAdd == 0) {
			newItemsSize = 0;
			return 0;
		}
		UpdateInternal(StartIndex + Count, items.TakeL(itemsToAdd).ToArray(), out _, out newItemsSize);
		return itemsToAdd;
	}

	/// <summary>Writes <paramref name="items"/> from list index <paramref name="index"/>, replacing items up to the page's tip and appending beyond it.</summary>
	protected override void UpdateInternal(long index, TItem[] items, out long oldItemsSize, out long newItemsSize) {
		// Only a region that reaches the page's tip may be written
		CheckPageState(PageState.Loaded);
		Guard.Ensure(index + items.Length >= Count, "Illegal page region"); // must cover reach or exceed tip boundary, no internal region

		// Transform list index into page index
		index -= StartIndex;

		// Nothing to write case
		if (items.Length == 0) {
			oldItemsSize = 0;
			newItemsSize = 0;
			return;
		}

		// Replace items, then record their sizes in the header and their positions in memory
		Guard.Ensure(index + items.Length <= MaxItems, "Items exceed the page's room");
		var count = Count;
		var endIndex = index + items.Length;
		oldItemsSize = _itemOffsets[Math.Min(endIndex, count)] - _itemOffsets[index];
		Stream.Seek(_itemOffsets[index], SeekOrigin.Begin);
		var itemSizes = items.Select(x => Serializer.SerializeReturnSize(x, Writer)).ToArray();
		Stream.Seek(StartPosition + Object0SizeFieldOffset + index * ObjectSizeFieldSize, SeekOrigin.Begin);
		for (var i = 0; i < itemSizes.Length; i++) {
			Writer.Write(checked((ulong)itemSizes[i]));
			_itemOffsets[index + i + 1] = _itemOffsets[index + i] + itemSizes[i];
		}
		newItemsSize = _itemOffsets[endIndex] - _itemOffsets[index];

		// Items after the replaced ones move by the change in size, and so does the next page
		var sizeChange = newItemsSize - oldItemsSize;
		for (var i = endIndex + 1; i <= count; i++)
			_itemOffsets[i] += sizeChange;
		NextPagePosition += sizeChange;
		_version++;
	}

	/// <summary>Removes the last <paramref name="count"/> items, clearing their sizes and cutting their bytes from the end of the stream.</summary>
	protected override void EraseFromEndInternal(long count, out long oldItemsSize) {
		// Clear the removed items' sizes, then cut their bytes, which end the stream since only the last page shrinks
		CheckPageState(PageState.Loaded);
		var removeFrom = Count - count;
		oldItemsSize = _itemOffsets[Count] - _itemOffsets[removeFrom];
		Stream.Seek(StartPosition + Object0SizeFieldOffset + removeFrom * ObjectSizeFieldSize, SeekOrigin.Begin);
		for (var i = 0L; i < count; i++)
			Writer.Write(0UL);
		Stream.SetLength(Stream.Length - oldItemsSize);

		// The next page now begins where the remaining items end
		NextPagePosition = _itemOffsets[removeFrom];
		_version++;
	}

	private long GetItem0DataOffset() => StartPosition + Object0SizeFieldOffset + MaxItems * ObjectSizeFieldSize;

}
