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

namespace Sphere10.Framework;

/// <summary>
/// A stream-mapped B+ tree dictionary that persists all nodes as fixed-size records written
/// directly to the backing <see cref="Stream"/>. Each node is serialized as a contiguous record
/// with a fixed layout determined by the tree order and key/value serializer sizes.
///
/// <para>
/// In a B+ tree data entries (K+V) are stored only in leaf nodes, which are linked for efficient
/// sequential access. Internal nodes hold separator keys (K only) that guide searches.
/// </para>
///
/// <para>
/// Stream Layout:
/// <code>
/// [Header: 32 bytes]
/// [Node 0: nodeSize bytes]
/// [Node 1: nodeSize bytes]
/// ...
/// </code>
/// </para>
///
/// <para>
/// Header Format (32 bytes):
/// <code>
/// [RootIndex:     8 bytes (long)]  — index of root node, 0 if empty (1-based handles)
/// [Count:         8 bytes (long)]  — total number of key-value pairs
/// [FreeListCount: 4 bytes (int)]   — number of recycled node indices
/// [Reserved:     12 bytes]         — reserved for future use
/// </code>
/// </para>
///
/// <para>
/// Node Record Format (unified fixed size for both leaf and internal nodes):
/// <code>
/// [IsLeaf:      1 byte]
/// [KeyCount:    4 bytes (int)]    — leaf: entry count, internal: separator key count
/// [ChildCount:  4 bytes (int)]    — internal: child count, leaf: 0
/// [NextLeaf:    8 bytes (long)]   — leaf: next leaf handle, internal: NoNode
/// [Entries:     (order) × (keySize + valueSize) bytes]
///     Leaf nodes use full K+V slots; internal nodes use only the keySize portion.
/// [Children:    (order + 1) × 8 bytes (long handles)]
///     Used by internal nodes; unused by leaf nodes.
/// </code>
/// </para>
///
/// <para>
/// Free list: a node the tree no longer needs is pushed on a free list, and the next new node takes its place instead of
/// extending the stream. The list given to the constructor decides how long that lasts. A stored list keeps the freed
/// nodes across a close and reopen. Without one the tree keeps the list in memory, so the nodes freed in one lifetime
/// of the tree are never used again by a later one and their space is lost.
/// </para>
/// </summary>
/// <typeparam name="K">Key type. Must have a constant-size serializer.</typeparam>
/// <typeparam name="V">Value type. Must have a constant-size serializer.</typeparam>
public class StreamMappedBTreePlus<K, V> : BTreePlus<K, V, long>, IDisposable {
	public const int HeaderSize = 32;

	/// <summary>
	/// Sentinel value representing "no node". Equal to <c>default(long)</c> so that
	/// <see cref="BTreePlus{K,V,TNode}"/> can use <c>default(TNode)</c> to represent a null node.
	/// Node handles exposed to the base class are 1-based; the underlying store uses 0-based indices.
	/// </summary>
	public const long NoNode = 0L;

	// Node record field offsets
	private const int IsLeafOffset = 0;
	private const int KeyCountOffset = 1;
	private const int ChildCountOffset = 5;
	private const int NextLeafOffset = 9;
	private const int EntriesOffset = 17;

	// Header field offsets and lengths
	private const int RootIndexOffset = 0;
	private const int RootIndexLength = sizeof(long);
	private const int CountOffset = RootIndexOffset + RootIndexLength;
	private const int CountLength = sizeof(long);
	private const int FreeListCountOffset = CountOffset + CountLength;
	private const int FreeListCountLength = sizeof(int);

	private readonly Stream _stream;
	private readonly EndianBitConverter _bitConverter;
	private readonly EndianBinaryReader _reader;
	private readonly EndianBinaryWriter _writer;
	private readonly IItemSerializer<K> _keySerializer;
	private readonly IItemSerializer<V> _valueSerializer;
	private readonly Endianness _endianness;
	private readonly int _keySize;
	private readonly int _valueSize;
	private readonly int _entrySize;
	private readonly int _childrenOffset;
	private readonly int _nodeSize;
	private readonly IStack<long> _freeList;
	private readonly StreamMappedProperty<long> _rootIndexProperty;
	private readonly StreamMappedProperty<long> _countProperty;
	private readonly StreamMappedProperty<int> _freeListCountProperty;
	private long _nodeCount;
	private int _freeNodeCount;
	private bool _disposed;

	/// <summary>Creates a new tree in an empty stream using the framework's recommended order.</summary>
	/// <remarks>Existing trees must be reopened with their original explicit order and serializer layout.</remarks>
	public StreamMappedBTreePlus(
		Stream stream,
		IItemSerializer<K> keySerializer,
		IItemSerializer<V> valueSerializer,
		IComparer<K> keyComparer = null,
		Endianness endianness = Sphere10FrameworkDefaults.Endianness)
		: this(Sphere10FrameworkDefaults.StreamMappedBTreePlusOrder, RequireEmptyStream(stream), keySerializer, valueSerializer, keyComparer, endianness) {
	}

	/// <summary>
	/// Creates a new stream-mapped B+ tree or opens an existing one from the given stream.
	/// </summary>
	/// <param name="order">B+ tree order (minimum 3).</param>
	/// <param name="stream">Backing stream for persistent storage.</param>
	/// <param name="keySerializer">Constant-size serializer for keys.</param>
	/// <param name="valueSerializer">Constant-size serializer for values.</param>
	/// <param name="keyComparer">Optional key comparer; defaults to <see cref="Comparer{K}.Default"/>.</param>
	/// <param name="endianness">Byte order for all binary encoding.</param>
	/// <param name="freeList">
	/// Holds the nodes the tree freed, so that new nodes take their place. Supply a stored stack that this tree alone uses to keep
	/// them across a close and reopen. It must be empty for a new tree, and for an existing tree it must be the one the tree was
	/// last written with or be empty. When omitted the list is kept in memory and is lost when the tree is closed.
	/// </param>
	public StreamMappedBTreePlus(
		int order,
		Stream stream,
		IItemSerializer<K> keySerializer,
		IItemSerializer<V> valueSerializer,
		IComparer<K> keyComparer = null,
		Endianness endianness = Sphere10FrameworkDefaults.Endianness,
		IStack<long> freeList = null)
		: base(order, keyComparer) {
		Guard.ArgumentNotNull(stream, nameof(stream));
		Guard.Argument(stream.CanSeek && stream.CanRead, nameof(stream), "Tree storage must support reading and seeking.");
		Guard.ArgumentNotNull(keySerializer, nameof(keySerializer));
		Guard.ArgumentNotNull(valueSerializer, nameof(valueSerializer));
		Guard.Argument(keySerializer.IsConstantSize, nameof(keySerializer), "Key serializer must be constant-size.");
		Guard.Argument(valueSerializer.IsConstantSize, nameof(valueSerializer), "Value serializer must be constant-size.");

		_stream = stream;
		_keySerializer = keySerializer;
		_valueSerializer = valueSerializer;
		_endianness = endianness;
		_bitConverter = EndianBitConverter.For(endianness);
		_reader = new EndianBinaryReader(_bitConverter, stream);
		_writer = new EndianBinaryWriter(_bitConverter, stream);
		_keySize = checked((int)keySerializer.ConstantSize);
		_valueSize = checked((int)valueSerializer.ConstantSize);
		_entrySize = checked(_keySize + _valueSize);
		_freeList = freeList ?? new StackAdapter<long>(new ExtendedList<long>());
		_freeNodeCount = checked((int)_freeList.Count);

		// Compute derived layout values
		// During splits, a node temporarily holds up to (order) keys/entries and (order + 1) children,
		// so we allocate one extra slot for entries and children beyond the steady-state maximum.
		var MaxEntrySlots = order;           // order - 1 steady-state + 1 overflow during split
		var MaxChildSlots = checked(order + 1);       // order steady-state + 1 overflow during split
		_childrenOffset = checked(EntriesOffset + (MaxEntrySlots * _entrySize));
		_nodeSize = checked(_childrenOffset + (MaxChildSlots * sizeof(long)));

		ValidateExistingStorage();

		// Header properties — cached, write-through stream-mapped values
		_rootIndexProperty = StreamMappedProperty.From(_stream, RootIndexOffset, RootIndexLength, PrimitiveSerializer<long>.Instance, _reader, _writer, useCache: true);
		_countProperty = StreamMappedProperty.From(_stream, CountOffset, CountLength, PrimitiveSerializer<long>.Instance, _reader, _writer, useCache: true);
		_freeListCountProperty = StreamMappedProperty.From(_stream, FreeListCountOffset, FreeListCountLength, PrimitiveSerializer<int>.Instance, _reader, _writer, useCache: true);

		if (stream.Length == 0) {
			// Initialize a new tree, which has freed no node yet
			Guard.Argument(_freeNodeCount == 0, nameof(freeList), "A new tree needs an empty free list.");
			_stream.SetLength(HeaderSize);
			_rootIndexProperty.Value = NoNode;
			_countProperty.Value = 0;
			_freeListCountProperty.Value = 0;
			Count = 0;
			_nodeCount = 0;
		} else {
			// Load existing tree from stream
			if (_stream.Length < HeaderSize)
				throw new InvalidDataFormatException("Stream is too short to contain a valid StreamMappedBTreePlus header.");
			Count = (int)_countProperty.Value;
			_nodeCount = (_stream.Length - HeaderSize) / _nodeSize;
		}
	}

	#region Root Management

	public Stream Stream => _stream;

	public IItemSerializer<K> KeySerializer => _keySerializer;

	public IItemSerializer<V> ValueSerializer => _valueSerializer;

	protected override bool HasRoot => _rootIndexProperty.Value != NoNode;

	protected override long Root => _rootIndexProperty.Value;

	protected override void SetRoot(long node) => _rootIndexProperty.Value = node;

	protected override void ClearRoot() => _rootIndexProperty.Value = NoNode;

	#endregion

	#region Node Lifecycle

	protected override long CreateLeafNode() {
		using BorrowArrayScope<byte>? rental = _nodeSize <= Sphere10FrameworkDefaults.StackBufferSize ? null : new BorrowArrayScope<byte>(_nodeSize);
		Span<byte> record = rental.HasValue ? rental.Value.Span : stackalloc byte[_nodeSize];
		record.Clear();
		record[IsLeafOffset] = 1;
		// KeyCount = 0, ChildCount = 0 are already zero after clear
		// NextLeaf = NoNode
		_bitConverter.WriteTo(NoNode, record, NextLeafOffset);
		// Initialize all children slots to NoNode (unused for leaves, but keeps the record clean)
		for (var index = 0; index < Order + 1; index++)
			_bitConverter.WriteTo(NoNode, record, _childrenOffset + (index * sizeof(long)));
		return AllocateNode(record);
	}

	protected override long CreateInternalNode() {
		using BorrowArrayScope<byte>? rental = _nodeSize <= Sphere10FrameworkDefaults.StackBufferSize ? null : new BorrowArrayScope<byte>(_nodeSize);
		Span<byte> record = rental.HasValue ? rental.Value.Span : stackalloc byte[_nodeSize];
		record.Clear();
		record[IsLeafOffset] = 0;
		// KeyCount = 0, ChildCount = 0 are already zero after clear
		// NextLeaf = NoNode (not used for internal nodes)
		_bitConverter.WriteTo(NoNode, record, NextLeafOffset);
		// Initialize all children slots to NoNode
		for (var index = 0; index < Order + 1; index++)
			_bitConverter.WriteTo(NoNode, record, _childrenOffset + (index * sizeof(long)));
		return AllocateNode(record);
	}

	protected override void DeleteNode(long node) {
		// The tree counts its free nodes itself, since a stored list may be closed before the tree writes that count to its header
		_freeList.Push(node);
		_freeNodeCount++;
	}

	#endregion

	#region Node Properties

	protected override bool IsLeaf(long node) {
		_stream.Seek(GetNodeOffset(node) + IsLeafOffset, SeekOrigin.Begin);
		return _reader.ReadByte() != 0;
	}

	protected override int GetKeyCount(long node) {
		_stream.Seek(GetNodeOffset(node) + KeyCountOffset, SeekOrigin.Begin);
		return _reader.ReadInt32();
	}

	protected override int GetChildCount(long node) {
		_stream.Seek(GetNodeOffset(node) + ChildCountOffset, SeekOrigin.Begin);
		return _reader.ReadInt32();
	}

	#endregion

	#region Leaf Entry Operations

	protected override KeyValuePair<K, V> GetLeafEntry(long node, int index) {
		_stream.Seek(GetNodeOffset(node) + EntriesOffset + (index * _entrySize), SeekOrigin.Begin);
		var KeyBytes = _reader.ReadBytes(_keySize);
		var ValueBytes = _reader.ReadBytes(_valueSize);
		return new KeyValuePair<K, V>(
			_keySerializer.DeserializeBytes(KeyBytes, _endianness),
			_valueSerializer.DeserializeBytes(ValueBytes, _endianness));
	}

	protected override void SetLeafEntry(long node, int index, KeyValuePair<K, V> entry) {
		var KeyBytes = _keySerializer.SerializeToBytes(entry.Key, _endianness);
		var ValueBytes = _valueSerializer.SerializeToBytes(entry.Value, _endianness);
		_stream.Seek(GetNodeOffset(node) + EntriesOffset + (index * _entrySize), SeekOrigin.Begin);
		_writer.Write(KeyBytes, 0, _keySize);
		_writer.Write(ValueBytes, 0, _valueSize);
	}

	protected override void InsertLeafEntry(long node, int index, KeyValuePair<K, V> entry) {
		using BorrowArrayScope<byte>? rental = _nodeSize <= Sphere10FrameworkDefaults.StackBufferSize ? null : new BorrowArrayScope<byte>(_nodeSize);
		Span<byte> record = rental.HasValue ? rental.Value.Span : stackalloc byte[_nodeSize];
		ReadNode(node, record);
		var keyCount = _bitConverter.ToInt32(record, KeyCountOffset);

		// Shift entries right to make room
		if (index < keyCount)
			record.Slice(EntriesOffset + (index * _entrySize), (keyCount - index) * _entrySize)
				.CopyTo(record.Slice(EntriesOffset + ((index + 1) * _entrySize)));

		SerializeEntry(record, index, entry);
		_bitConverter.WriteTo(keyCount + 1, record, KeyCountOffset);
		WriteNode(node, record);
	}

	protected override void AddLeafEntry(long node, KeyValuePair<K, V> entry) {
		var KeyCount = GetKeyCount(node);
		var NodeOffset = GetNodeOffset(node);
		var KeyBytes = _keySerializer.SerializeToBytes(entry.Key, _endianness);
		var ValueBytes = _valueSerializer.SerializeToBytes(entry.Value, _endianness);
		_stream.Seek(NodeOffset + EntriesOffset + (KeyCount * _entrySize), SeekOrigin.Begin);
		_writer.Write(KeyBytes, 0, _keySize);
		_writer.Write(ValueBytes, 0, _valueSize);
		_stream.Seek(NodeOffset + KeyCountOffset, SeekOrigin.Begin);
		_writer.Write(KeyCount + 1);
	}

	protected override void RemoveLeafEntryAt(long node, int index) {
		using BorrowArrayScope<byte>? rental = _nodeSize <= Sphere10FrameworkDefaults.StackBufferSize ? null : new BorrowArrayScope<byte>(_nodeSize);
		Span<byte> record = rental.HasValue ? rental.Value.Span : stackalloc byte[_nodeSize];
		ReadNode(node, record);
		var keyCount = _bitConverter.ToInt32(record, KeyCountOffset);

		// Shift entries left
		if (index < keyCount - 1)
			record.Slice(EntriesOffset + ((index + 1) * _entrySize), (keyCount - index - 1) * _entrySize)
				.CopyTo(record.Slice(EntriesOffset + (index * _entrySize)));

		// Zero the vacated slot
		record.Slice(EntriesOffset + ((keyCount - 1) * _entrySize), _entrySize).Clear();
		_bitConverter.WriteTo(keyCount - 1, record, KeyCountOffset);
		WriteNode(node, record);
	}

	#endregion

	#region Internal Key Operations

	protected override K GetInternalKey(long node, int index) {
		_stream.Seek(GetNodeOffset(node) + EntriesOffset + (index * _entrySize), SeekOrigin.Begin);
		var KeyBytes = _reader.ReadBytes(_keySize);
		return _keySerializer.DeserializeBytes(KeyBytes, _endianness);
	}

	protected override void SetInternalKey(long node, int index, K key) {
		var KeyBytes = _keySerializer.SerializeToBytes(key, _endianness);
		_stream.Seek(GetNodeOffset(node) + EntriesOffset + (index * _entrySize), SeekOrigin.Begin);
		_writer.Write(KeyBytes, 0, _keySize);
	}

	protected override void InsertInternalKey(long node, int index, K key) {
		using BorrowArrayScope<byte>? rental = _nodeSize <= Sphere10FrameworkDefaults.StackBufferSize ? null : new BorrowArrayScope<byte>(_nodeSize);
		Span<byte> record = rental.HasValue ? rental.Value.Span : stackalloc byte[_nodeSize];
		ReadNode(node, record);
		var keyCount = _bitConverter.ToInt32(record, KeyCountOffset);

		// Shift entry slots right (full entrySize slots to preserve fixed layout)
		if (index < keyCount)
			record.Slice(EntriesOffset + (index * _entrySize), (keyCount - index) * _entrySize)
				.CopyTo(record.Slice(EntriesOffset + ((index + 1) * _entrySize)));

		SerializeKey(record, index, key);
		_bitConverter.WriteTo(keyCount + 1, record, KeyCountOffset);
		WriteNode(node, record);
	}

	protected override void AddInternalKey(long node, K key) {
		var KeyCount = GetKeyCount(node);
		var NodeOffset = GetNodeOffset(node);
		var KeyBytes = _keySerializer.SerializeToBytes(key, _endianness);
		_stream.Seek(NodeOffset + EntriesOffset + (KeyCount * _entrySize), SeekOrigin.Begin);
		_writer.Write(KeyBytes, 0, _keySize);
		_stream.Seek(NodeOffset + KeyCountOffset, SeekOrigin.Begin);
		_writer.Write(KeyCount + 1);
	}

	protected override void RemoveInternalKeyAt(long node, int index) {
		using BorrowArrayScope<byte>? rental = _nodeSize <= Sphere10FrameworkDefaults.StackBufferSize ? null : new BorrowArrayScope<byte>(_nodeSize);
		Span<byte> record = rental.HasValue ? rental.Value.Span : stackalloc byte[_nodeSize];
		ReadNode(node, record);
		var keyCount = _bitConverter.ToInt32(record, KeyCountOffset);

		// Shift entry slots left (full entrySize slots)
		if (index < keyCount - 1)
			record.Slice(EntriesOffset + ((index + 1) * _entrySize), (keyCount - index - 1) * _entrySize)
				.CopyTo(record.Slice(EntriesOffset + (index * _entrySize)));

		// Zero the vacated slot
		record.Slice(EntriesOffset + ((keyCount - 1) * _entrySize), _entrySize).Clear();
		_bitConverter.WriteTo(keyCount - 1, record, KeyCountOffset);
		WriteNode(node, record);
	}

	#endregion

	#region Child Operations

	protected override long GetChild(long node, int index) {
		_stream.Seek(GetNodeOffset(node) + _childrenOffset + (index * sizeof(long)), SeekOrigin.Begin);
		return _reader.ReadInt64();
	}

	protected override void SetChild(long node, int index, long child) {
		_stream.Seek(GetNodeOffset(node) + _childrenOffset + (index * sizeof(long)), SeekOrigin.Begin);
		_writer.Write(child);
	}

	protected override void InsertChild(long node, int index, long child) {
		using BorrowArrayScope<byte>? rental = _nodeSize <= Sphere10FrameworkDefaults.StackBufferSize ? null : new BorrowArrayScope<byte>(_nodeSize);
		Span<byte> record = rental.HasValue ? rental.Value.Span : stackalloc byte[_nodeSize];
		ReadNode(node, record);
		var childCount = _bitConverter.ToInt32(record, ChildCountOffset);

		// Shift children right
		if (index < childCount)
			record.Slice(_childrenOffset + (index * sizeof(long)), (childCount - index) * sizeof(long))
				.CopyTo(record.Slice(_childrenOffset + ((index + 1) * sizeof(long))));

		_bitConverter.WriteTo(child, record, _childrenOffset + (index * sizeof(long)));
		_bitConverter.WriteTo(childCount + 1, record, ChildCountOffset);
		WriteNode(node, record);
	}

	protected override void AddChild(long node, long child) {
		var ChildCount = GetChildCount(node);
		var NodeOffset = GetNodeOffset(node);
		_stream.Seek(NodeOffset + _childrenOffset + (ChildCount * sizeof(long)), SeekOrigin.Begin);
		_writer.Write(child);
		_stream.Seek(NodeOffset + ChildCountOffset, SeekOrigin.Begin);
		_writer.Write(ChildCount + 1);
	}

	protected override void RemoveChildAt(long node, int index) {
		using BorrowArrayScope<byte>? rental = _nodeSize <= Sphere10FrameworkDefaults.StackBufferSize ? null : new BorrowArrayScope<byte>(_nodeSize);
		Span<byte> record = rental.HasValue ? rental.Value.Span : stackalloc byte[_nodeSize];
		ReadNode(node, record);
		var childCount = _bitConverter.ToInt32(record, ChildCountOffset);

		// Shift children left
		if (index < childCount - 1)
			record.Slice(_childrenOffset + ((index + 1) * sizeof(long)), (childCount - index - 1) * sizeof(long))
				.CopyTo(record.Slice(_childrenOffset + (index * sizeof(long))));

		// Write NoNode into the vacated slot
		_bitConverter.WriteTo(NoNode, record, _childrenOffset + ((childCount - 1) * sizeof(long)));
		_bitConverter.WriteTo(childCount - 1, record, ChildCountOffset);
		WriteNode(node, record);
	}

	#endregion

	#region Leaf Link Operations

	protected override long GetNextLeaf(long leafNode) {
		_stream.Seek(GetNodeOffset(leafNode) + NextLeafOffset, SeekOrigin.Begin);
		return _reader.ReadInt64();
	}

	protected override void SetNextLeaf(long leafNode, long nextLeaf) {
		_stream.Seek(GetNodeOffset(leafNode) + NextLeafOffset, SeekOrigin.Begin);
		_writer.Write(nextLeaf);
	}

	#endregion

	#region Overrides — Persist Header After Mutations

	public override void Set(K key, V value, bool overwriteIfExists) {
		base.Set(key, value, overwriteIfExists);
		_countProperty.Value = Count;
		_freeListCountProperty.Value = _freeNodeCount;
	}

	public override bool Remove(K key) {
		var Result = base.Remove(key);
		if (Result) {
			_countProperty.Value = Count;
			_freeListCountProperty.Value = _freeNodeCount;
		}
		return Result;
	}

	public override void Clear() {
		base.Clear();
		_freeList.Clear();
		_freeNodeCount = 0;
		_nodeCount = 0;
		_stream.SetLength(HeaderSize);
		_countProperty.Value = Count;
		_freeListCountProperty.Value = 0;
	}

	#endregion

	#region IDisposable

	public void Dispose() {
		Dispose(true);
		GC.SuppressFinalize(this);
	}

	protected virtual void Dispose(bool disposing) {
		if (_disposed)
			return;
		if (disposing) {
			_countProperty.Value = Count;
			_freeListCountProperty.Value = _freeNodeCount;
			_writer.Flush();
		}
		_disposed = true;
	}

	#endregion

	#region Private — Storage Validation

	private static Stream RequireEmptyStream(Stream stream) {
		Guard.ArgumentNotNull(stream, nameof(stream));
		Guard.Argument(stream.CanSeek, nameof(stream), "Tree storage must support seeking.");
		Guard.Argument(stream.Length == 0, nameof(stream), "Opening an existing tree requires its original explicit order. Default-order construction is only supported for an empty stream.");
		return stream;
	}

	private void ValidateExistingStorage() {
		if (_stream.Length == 0)
			return;
		if (_stream.Length < HeaderSize)
			throw new InvalidDataFormatException("Stream is too short to contain a valid StreamMappedBTreePlus header.");
		if ((_stream.Length - HeaderSize) % _nodeSize != 0)
			throw new InvalidDataFormatException("Tree storage is not aligned with the supplied order and serializer sizes. Reopen with the original layout.");

		var position = _stream.Position;
		try {
			_stream.Position = 0;
			var root = _reader.ReadInt64();
			var count = _reader.ReadInt64();
			var freeCount = _reader.ReadInt32();
			var nodeCount = (_stream.Length - HeaderSize) / _nodeSize;
			if (count < 0 || count > int.MaxValue || count > nodeCount * (Order - 1L))
				throw new InvalidDataFormatException("Tree header contains an invalid entry count.");
			if (freeCount < 0 || freeCount > nodeCount)
				throw new InvalidDataFormatException("Tree header contains an invalid recycled-node count.");
			if (_freeNodeCount != 0 && _freeNodeCount != freeCount)
				throw new InvalidDataFormatException("The supplied free list is not this tree's. Its size differs from the recycled-node count in the tree header.");
			if ((count == 0) != (root == NoNode))
				throw new InvalidDataFormatException("Tree root and entry count disagree.");
			if (root != NoNode) {
				if (root <= 0 || root > nodeCount)
					throw new InvalidDataFormatException("Tree root is outside the supplied storage layout.");
				_stream.Position = HeaderSize + ((root - 1) * _nodeSize);
				var isLeaf = _reader.ReadByte();
				var keyCount = _reader.ReadInt32();
				var childCount = _reader.ReadInt32();
				if (isLeaf > 1 || keyCount < 1 || keyCount >= Order || childCount < 0 || childCount > Order
					|| (isLeaf == 1 ? childCount != 0 : childCount != keyCount + 1))
					throw new InvalidDataFormatException("Tree root record is inconsistent with the supplied layout.");
			}
		} finally {
			_stream.Position = position;
		}
	}

	#endregion

	#region Private — Node I/O

	/// <summary>
	/// Converts a 1-based node handle to a 0-based store index.
	/// </summary>
	private static long HandleToIndex(long handle) => handle - 1;

	/// <summary>
	/// Converts a 0-based store index to a 1-based node handle.
	/// </summary>
	private static long IndexToHandle(long index) => index + 1;

	private long GetNodeOffset(long handle) => HeaderSize + (HandleToIndex(handle) * _nodeSize);

	private void ReadNode(long handle, Span<byte> record) {
		_stream.Seek(GetNodeOffset(handle), SeekOrigin.Begin);
		_stream.ReadExactly(record[.._nodeSize]);
	}

	private void WriteNode(long handle, ReadOnlySpan<byte> record) {
		_stream.Seek(GetNodeOffset(handle), SeekOrigin.Begin);
		_stream.Write(record[.._nodeSize]);
	}

	// Writes a new node over the last freed one, or at the end of the stream when no node is free
	private long AllocateNode(ReadOnlySpan<byte> record) {
		// A freed node is taken first, and a list that names a node the stream does not hold is not this tree's
		if (_freeList.TryPop(out var recycled)) {
			_freeNodeCount--;
			if (recycled <= NoNode || recycled > _nodeCount)
				throw new InvalidDataFormatException("The free list names a node outside the tree's storage.");
			WriteNode(recycled, record);
			return recycled;
		}

		// Otherwise the stream grows by one node
		var newHandle = IndexToHandle(_nodeCount);
		_nodeCount++;
		WriteNode(newHandle, record);
		return newHandle;
	}

	#endregion

	#region Private — Serialization Helpers

	/// <summary>
	/// Serializes a full K+V entry into an entry slot in the record. Used for leaf nodes.
	/// </summary>
	private void SerializeEntry(Span<byte> record, int entryIndex, KeyValuePair<K, V> entry) {
		var offset = EntriesOffset + (entryIndex * _entrySize);
		var keyBytes = _keySerializer.SerializeToBytes(entry.Key, _endianness);
		keyBytes.AsSpan(0, _keySize).CopyTo(record.Slice(offset, _keySize));
		var valueBytes = _valueSerializer.SerializeToBytes(entry.Value, _endianness);
		valueBytes.AsSpan(0, _valueSize).CopyTo(record.Slice(offset + _keySize, _valueSize));
	}

	/// <summary>
	/// Serializes only the key (K) into an entry slot in the record. Used for internal node separator keys.
	/// The value portion of the slot is left untouched (padding).
	/// </summary>
	private void SerializeKey(Span<byte> record, int entryIndex, K key) {
		var offset = EntriesOffset + (entryIndex * _entrySize);
		var keyBytes = _keySerializer.SerializeToBytes(key, _endianness);
		keyBytes.AsSpan(0, _keySize).CopyTo(record.Slice(offset, _keySize));
	}

	#endregion
}
