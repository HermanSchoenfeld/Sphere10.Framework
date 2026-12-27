// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Sphere10.Framework;

/// <summary>
/// A memory buffer whose entire contents reside in a contiguous block of memory. Operations are batch optimized thus suitable for image/data manipulations of small - mid size.
/// For larger buffers whose contents should be paged use <see cref="MemoryPagedBuffer"/>.
/// <remarks>
/// - Setting the initialCapacity accurately can yield 100x performance gains since resizing the array can be expensive.
/// - All enumerable results are implemented as arrays and arguments are not checked for performance.
/// - A change stops the enumerations running over the buffer, except a write that changes nothing (an empty write, update, insert or remove,
///   or growth by no bytes), as on the paged and stream-mapped buffers.
/// </remarks>
/// </summary>
public sealed class MemoryBuffer : RangedListBase<byte>, IBuffer {
	public const long DefaultBlockGrowth = 65536;
	public const long DefaultMaxSize = long.MaxValue;
	private byte[] _internalArray;
	private long _length;
	private readonly long _initialCapacity;
	private readonly long _blockGrowthSize;
	private readonly long _maxCapacity;
	private int _openViews;

	public MemoryBuffer() : this(0, DefaultBlockGrowth) {
	}

	public MemoryBuffer(long initialCapacity, long blockGrowthSize)
		: this(initialCapacity, blockGrowthSize, DefaultMaxSize) {
	}

	public MemoryBuffer(long initialCapacity, long blockGrowthSize, long maxCapacity)
		: this(new byte[initialCapacity], 0, blockGrowthSize, maxCapacity) {
	}

	public MemoryBuffer(byte[] fixedArray)
		: this(fixedArray, fixedArray.Length, 0, fixedArray.Length) {
	}

	private MemoryBuffer(byte[] internalArray, long currentSize, long capacityGrowthSize, long maxCapacity) {
		_internalArray = internalArray;
		_initialCapacity = internalArray.Length;
		_length = currentSize;
		_blockGrowthSize = capacityGrowthSize;
		_maxCapacity = maxCapacity;
	}

	public long CapacityGrowthSize => _blockGrowthSize;

	public long MaxCapacity => _maxCapacity;

	public override long Count => _length;

	public override byte Read(long index) {
		CheckRange(index, 1);
		return _internalArray[index];
	}

	public override void Add(byte item) {
		CheckNoOpenViews();
		GrowSpaceIfRequired(1);
		UpdateVersion();
		_internalArray[_length++] = item;
	}

	public override void Update(long index, byte item) {
		CheckRange(index, 1);
		UpdateVersion();
		_internalArray[index] = item;
	}

	public override void Insert(long index, byte item) {
		CheckIndex(index, allowAtEnd: true);
		CheckNoOpenViews();
		GrowSpaceIfRequired(1);
		UpdateVersion();
		Array.Copy(_internalArray, index, _internalArray, index + 1, _length - index);
		_internalArray[index] = item;
		_length++;
	}

	public override IEnumerator<byte> GetEnumerator() {
		var version = Version;
		for (var index = 0L; ; index++) {
			// Check the version before the length, or a change that leaves the enumeration past the end would end it as if complete
			CheckVersion(version);
			if (index >= _length)
				yield break;
			yield return _internalArray[index];
		}
	}

	public override long[] IndexOfRange(IEnumerable<byte> items) {
		Guard.ArgumentNotNull(items, nameof(items));
		var results = new List<long>();
		var itemsArr = items as byte[] ?? items.ToArray();
		for (var i = 0L; i < _internalArray.Length; i++) {
			var arrayByte = _internalArray[i];
			foreach (var compareByte in itemsArr) {
				if (compareByte == arrayByte) {
					results.Add(i);
					break;
				}
			}
		}
		return results.ToArray();
	}

	public override IEnumerable<byte> ReadRange(long index, long count) {
		CheckRange(index, count);
		var indexI = Tools.Collection.CheckNotImplemented64bitAddressingIndex(index);
		var endIndex = Math.Min(index + count - 1, _length - 1);
		var readCount = endIndex - index + 1;
		if (readCount <= 0)
			return Array.Empty<byte>();
		var readCountI = Tools.Collection.CheckNotImplemented64bitAddressingLength(readCount);
		var readResult = new byte[readCountI];
		CopyRange(indexI, readResult);
		return readResult;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public ReadOnlySpan<byte> ReadSpan(long index, long count) => AsSpan(index, count);

	public void ReadRange(long index, Span<byte> destination) {
		CheckRange(index, destination.Length);
		var indexI = Tools.Collection.CheckNotImplemented64bitAddressingIndex(index);
		CopyRange(indexI, destination);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override void AddRange(IEnumerable<byte> items) {
		Guard.ArgumentNotNull(items, nameof(items));
		AddRange(items as byte[] ?? items.ToArray());
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void AddRange(ReadOnlySpan<byte> items) => Write(_length, items);

	public void Write(long index, ReadOnlySpan<byte> items) {
		// An empty write inside the buffer changes nothing and stops no enumeration
		if (items.IsEmpty && index <= _length)
			return;
		var newBytesCount = Math.Max(index + items.Length, _length) - _length;
		if (newBytesCount > 0)
			CheckNoOpenViews();

		GrowSpaceIfRequired(newBytesCount);
		UpdateVersion();

		if (items.Length == 1)
			_internalArray[index] = items[0];
		else {
			var indexI = Tools.Collection.CheckNotImplemented64bitAddressingIndex(index);
			items.CopyTo(_internalArray.AsSpan(indexI, items.Length));
		}

		_length += newBytesCount;
	}

	/// <summary>Grows the buffer to <paramref name="totalBytes"/> bytes, adding zeros as <see cref="ExpandBy"/> does for the bytes it lacks.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="totalBytes"/> is less than the count or more than <see cref="MaxCapacity"/>.</exception>
	public void ExpandTo(long totalBytes) {
		Guard.ArgumentInRange(totalBytes, _length, MaxCapacity, nameof(totalBytes), "Allocated space would either not contain existing items or exceed max capacity");
		var newBytes = totalBytes - _length;
		if (newBytes > 0)
			ExpandBy(newBytes);
	}

	/// <summary>Grows the buffer by <paramref name="newBytes"/> zeros.</summary>
	/// <remarks>A remove or clear leaves older bytes in the array past the count, and the grown bytes are zeroed over them, as a paged buffer's are.</remarks>
	public void ExpandBy(long newBytes) {
		Guard.ArgumentInRange(newBytes, 0, long.MaxValue, nameof(newBytes));
		if (newBytes == 0)
			return;
		CheckNoOpenViews();
		GrowSpaceIfRequired(newBytes);
		UpdateVersion();

		// Zero only the grown region, which may hold bytes that a remove or clear left behind
		var indexI = Tools.Collection.CheckNotImplemented64bitAddressingIndex(_length);
		var newBytesI = Tools.Collection.CheckNotImplemented64bitAddressingLength(newBytes);
		_internalArray.AsSpan(indexI, newBytesI).Clear();
		_length += newBytes;
	}

	public override void UpdateRange(long index, IEnumerable<byte> items) {
		Guard.ArgumentNotNull(items, nameof(items));
		UpdateRange(index, items as byte[] ?? items.ToArray());
	}

	public void UpdateRange(long index, ReadOnlySpan<byte> items) {
		CheckRange(index, items.Length);
		if (items.IsEmpty)
			return;
		var indexI = Tools.Collection.CheckNotImplemented64bitAddressingIndex(index);
		UpdateVersion();
		items.CopyTo(_internalArray.AsSpan(indexI, items.Length));
	}

	public override void InsertRange(long index, IEnumerable<byte> items) => InsertRange(index, items as byte[] ?? items.ToArray());

	public void InsertRange(long index, ReadOnlySpan<byte> items) {
		CheckIndex(index, allowAtEnd: true);
		if (items.IsEmpty)
			return;
		CheckNoOpenViews();
		var indexI = Tools.Collection.CheckNotImplemented64bitAddressingIndex(index);
		GrowSpaceIfRequired(items.Length);
		UpdateVersion();
		var capacity = _internalArray.Length - _length;
		if (items.Length > capacity)
			throw new ArgumentException("Insufficient capacity", nameof(items));

		// Use Array.Copy to move original items, since handles overlap scenarios
		Array.Copy(_internalArray, index, _internalArray, index + items.Length, _length - index);
		items.CopyTo(_internalArray.AsSpan(indexI, items.Length));
		_length += items.Length;
	}

	public override void RemoveRange(long index, long count) {
		CheckRange(index, count);
		if (count == 0)
			return;
		CheckNoOpenViews();
		var indexI = Tools.Collection.CheckNotImplemented64bitAddressingIndex(index);
		var countI = Tools.Collection.CheckNotImplemented64bitAddressingLength(count);
		UpdateVersion();

		// Use Array.Copy to move original items, since handles overlap scenarios
		Array.Copy(_internalArray, indexI + countI, _internalArray, index, (_length - (index + count)));
		_length -= count;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Span<byte> AsSpan() => AsSpan(0);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Span<byte> AsSpan(long index) {
		var indexI = Tools.Collection.CheckNotImplemented64bitAddressingIndex(index);
		var lengthI = Tools.Collection.CheckNotImplemented64bitAddressingLength(_length - index);
		return AsSpan(indexI, lengthI);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Span<byte> AsSpan(long index, long count) {
		if (index == _length && count == 0)
			return Span<byte>.Empty;

		var indexI = Tools.Collection.CheckNotImplemented64bitAddressingIndex(index);
		var countI = Tools.Collection.CheckNotImplemented64bitAddressingLength(count);
		return _internalArray.AsSpan(indexI, countI);
	}

	/// <inheritdoc />
	/// <remarks>
	/// The view refers to the internal array. Operations that change <see cref="Count"/> throw <see cref="InvalidOperationException"/> while a view
	/// is open, because they may move, shift or detach that array. Opening and closing the view each count as a modification for enumerators.
	/// </remarks>
	public BufferSpanScope EnterSpanScope(long index, long count) {
		CheckRange(index, count);
		if (count == 0)
			return default;
		UpdateVersion();
		_openViews++;
		return new BufferSpanScope(this, AsMemory(index, count));
	}

	/// <inheritdoc />
	/// <remarks>The view refers to the internal array, and operations that change <see cref="Count"/> throw while it is open.</remarks>
	public ReadOnlyBufferSpanScope EnterReadOnlySpanScope(long index, long count) {
		CheckRange(index, count);
		if (count == 0)
			return default;
		_openViews++;
		return new ReadOnlyBufferSpanScope(this, AsMemory(index, count));
	}

	public override void Clear() {
		CheckNoOpenViews();
		UpdateVersion();
		var initialCapacityI = Tools.Collection.CheckNotImplemented64bitAddressingLength(_initialCapacity);
		Array.Resize(ref _internalArray, initialCapacityI);
		_length = 0;
	}

	/// <summary>Releases a view that <see cref="EnterSpanScope"/> or <see cref="EnterReadOnlySpanScope"/> opened.</summary>
	internal void CloseView(bool writable) {
		if (writable)
			UpdateVersion();
		_openViews--;
	}

	/// <summary>Returns a range of the internal array as memory, for views that refer to the bytes in place.</summary>
	internal Memory<byte> AsMemory(long index, long count) {
		var indexI = Tools.Collection.CheckNotImplemented64bitAddressingIndex(index);
		var countI = Tools.Collection.CheckNotImplemented64bitAddressingLength(count);
		return _internalArray.AsMemory(indexI, countI);
	}

	private void CopyRange(int index, Span<byte> destination) => _internalArray.AsSpan(index, destination.Length).CopyTo(destination);

	private void CheckNoOpenViews() {
		if (_openViews > 0)
			throw new InvalidOperationException("The operation would move or drop bytes that an open view refers to. Dispose the views first.");
	}

	private void GrowSpaceIfRequired(long newBytes) {
		var newCapacity = _length + newBytes;

		// check if don't need to grow capacity
		if (newCapacity <= _internalArray.Length)
			return;

		// check if growth exceeds max
		if (newCapacity > _maxCapacity || _blockGrowthSize == 0)
			throw new ArgumentException("Insufficient capacity");

		// determine how many new bytes are actually needed
		var actualNewBytes = newBytes - (_internalArray.Length - _length);
		Debug.Assert(actualNewBytes > 0);

		// calc the new capacity (grows in blocks)
		var remainingGrowthCapacity = _maxCapacity - _internalArray.Length;
		var growAmount = (int)Math.Min(Math.Ceiling(actualNewBytes / (double)_blockGrowthSize) * _blockGrowthSize, remainingGrowthCapacity);
		Debug.Assert(_internalArray.Length + growAmount <= _maxCapacity);

		// Re-allocate internal array
		Array.Resize(ref _internalArray, _internalArray.Length + growAmount);
	}

}

