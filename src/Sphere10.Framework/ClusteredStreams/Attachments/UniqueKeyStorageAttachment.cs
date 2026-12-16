// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework;

/// <summary>
/// A scalable unique key storage attachment that persists the reverse index (key → position) in
/// a stream-mapped B-tree rather than an in-memory dictionary. The forward mapping (position → key)
/// is stored in a <see cref="StreamPagedList{TData}"/>.
///
/// This is a <see cref="CompositeStorageAttachmentBase"/> that composes three child attachments:
/// a <see cref="PagedListStorageAttachmentBase{TData}"/> for the paged list (forward mapping),
/// a <see cref="StackStorageAttachment{TData}"/> for the free list of the B-tree
/// and a <see cref="BTreeStorageAttachment{TKey,TValue}"/> for the B-tree (reverse mapping).
/// </summary>
/// <remarks>
/// Each child takes one reserved stream, in that order. The stored free list holds the nodes that the B-tree freed, so the tree
/// uses them again after the container is closed and opened. Storage written when this attachment had no free list reserves one
/// stream fewer for it and is refused.
/// </remarks>
public class UniqueKeyStorageAttachment<TKey> : CompositeStorageAttachmentBase, IReadOnlyDictionary<TKey, long> {
	private readonly PagedListStorageAttachment<TKey> _pagedListStore;
	private readonly BTreeStorageAttachment<TKey, long> _btreeStore;

	public UniqueKeyStorageAttachment(ClusteredStreams streams, string attachmentID, IItemSerializer<TKey> keySerializer, IEqualityComparer<TKey> keyComparer)
		: this(streams, attachmentID, keySerializer, keyComparer, Sphere10FrameworkDefaults.IndexBTreeOrder) {
	}

	public UniqueKeyStorageAttachment(
		ClusteredStreams streams,
		string attachmentID,
		IItemSerializer<TKey> keySerializer,
		IEqualityComparer<TKey> keyComparer,
		int bTreeOrder = Sphere10FrameworkDefaults.IndexBTreeOrder
	)
		: this(streams, attachmentID, keySerializer, keyComparer, new BTreeSpec(BTreeType.BTree, bTreeOrder)) {
	}

	public UniqueKeyStorageAttachment(
		ClusteredStreams streams,
		string attachmentID,
		IItemSerializer<TKey> keySerializer,
		IEqualityComparer<TKey> keyComparer,
		BTreeSpec bTreeSpec
	)
		: this(streams, attachmentID, keySerializer, Comparer<TKey>.Default, bTreeSpec) {
		Guard.ArgumentNotNull(keyComparer, nameof(keyComparer));
	}

	public UniqueKeyStorageAttachment(ClusteredStreams streams, string attachmentID, IItemSerializer<TKey> keySerializer, IComparer<TKey> keyComparer)
		: this(streams, attachmentID, keySerializer, keyComparer, Sphere10FrameworkDefaults.IndexBTreeOrder) {
	}

	public UniqueKeyStorageAttachment(
		ClusteredStreams streams,
		string attachmentID,
		IItemSerializer<TKey> keySerializer,
		IComparer<TKey> keyComparer,
		int bTreeOrder = Sphere10FrameworkDefaults.IndexBTreeOrder
	)
		: this(streams, attachmentID, keySerializer, keyComparer, new BTreeSpec(BTreeType.BTree, bTreeOrder)) {
	}

	public UniqueKeyStorageAttachment(
		ClusteredStreams streams,
		string attachmentID,
		IItemSerializer<TKey> keySerializer,
		IComparer<TKey> keyComparer,
		BTreeSpec bTreeSpec
	)
		: this(
			streams,
			attachmentID,
			keySerializer,
			keyComparer,
			bTreeSpec,
			new StackStorageAttachment<long>(streams, attachmentID + Sphere10FrameworkDefaults.FreeListAttachmentNameSuffix, PrimitiveSerializer<long>.Instance)
		) {
		Guard.ArgumentNotNull(keySerializer, nameof(keySerializer));
		Guard.Argument(keySerializer.IsConstantSize, nameof(keySerializer), "Key serializer must be a constant-length serializer.");
	}

	// Creates the other children around the free list, which is both a child of this attachment and the free list of its B-tree
	private UniqueKeyStorageAttachment(
		ClusteredStreams streams,
		string attachmentID,
		IItemSerializer<TKey> keySerializer,
		IComparer<TKey> keyComparer,
		BTreeSpec bTreeSpec,
		StackStorageAttachment<long> freeListStore
	)
		: this(
			streams,
			attachmentID,
			new PagedListStorageAttachment<TKey>(streams, attachmentID + Sphere10FrameworkDefaults.PagedListAttachmentNameSuffix, keySerializer),
			freeListStore,
			new BTreeStorageAttachment<TKey, long>(
				streams,
				attachmentID + Sphere10FrameworkDefaults.BTreeAttachmentNameSuffix,
				keySerializer,
				PrimitiveSerializer<long>.Instance,
				keyComparer ?? Comparer<TKey>.Default,
				bTreeSpec,
				freeListStore
			)
		) {
	}

	// Registers the children. The free list comes before the B-tree, so that it is attached by the time the tree opens
	private UniqueKeyStorageAttachment(
		ClusteredStreams streams,
		string attachmentID,
		PagedListStorageAttachment<TKey> pagedListStore,
		StackStorageAttachment<long> freeListStore,
		BTreeStorageAttachment<TKey, long> btreeStore
	) : base(streams, attachmentID, pagedListStore, freeListStore, btreeStore) {
		_pagedListStore = pagedListStore;
		_btreeStore = btreeStore;
	}

	public BTreeSpec Spec => _btreeStore.Spec;

	public int Count => IsAttached ? _btreeStore.Tree.Count : 0;

	public IEnumerable<TKey> Keys {
		get {
			CheckAttached();
			return _btreeStore.Select(Kvp => Kvp.Key).ToArray();
		}
	}

	public IEnumerable<long> Values {
		get {
			CheckAttached();
			return _btreeStore.Select(Kvp => Kvp.Value).ToArray();
		}
	}

	public bool ContainsKey(TKey key) {
		CheckAttached();
		return _btreeStore.ContainsKey(key);
	}

	public bool TryGetValue(TKey key, out long value) {
		CheckAttached();
		return _btreeStore.TryGetValue(key, out value);
	}

	public TKey Read(long index) {
		CheckAttached();
		return _pagedListStore.Read(index);
	}

	public byte[] ReadBytes(long index) {
		CheckAttached();
		using (Streams.EnterAccessScope()) {
			_pagedListStore.ReadItemBytes(index, 0, null, out var Bytes);
			return Bytes;
		}
	}

	public void Add(long index, TKey key) {
		CheckAttached();
		using (Streams.EnterAccessScope()) {
			Guard.Argument(index == _pagedListStore.Count, nameof(index), "Index mismatches with expected index in store");
			_btreeStore.Tree.Add(key, index);
			_pagedListStore.Add(key);
		}
	}

	public void Update(long index, TKey key) {
		CheckAttached();
		using (Streams.EnterAccessScope()) {
			RemoveKeyOf(index);
			_btreeStore.Tree.Add(key, index);
			_pagedListStore.Update(index, key);
		}
	}

	public void Insert(long index, TKey key) {
		CheckAttached();
		using (Streams.EnterAccessScope()) {
			Guard.Ensure(!_btreeStore.Tree.ContainsKey(key));
			_pagedListStore.Insert(index, key);
			RebuildBTree();
		}
	}

	public void Remove(long index) {
		CheckAttached();
		using (Streams.EnterAccessScope()) {
			_pagedListStore.RemoveAt(index);
			RebuildBTree();
		}
	}

	public void Reap(long index) {
		CheckAttached();
		using (Streams.EnterAccessScope())
			RemoveKeyOf(index);
	}

	public void Clear() {
		CheckAttached();
		using (Streams.EnterAccessScope()) {
			_btreeStore.Tree.Clear();
			_pagedListStore.Clear();
		}
	}

	public IEnumerator<KeyValuePair<TKey, long>> GetEnumerator() {
		CheckAttached();
		using (Streams.EnterAccessScope())
			return _btreeStore.Tree.ToList().GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public long this[TKey key] {
		get {
			CheckAttached();
			using (Streams.EnterAccessScope())
				return _btreeStore.Tree[key];
		}
	}

	public override void Attach() {
		base.Attach();
		using (Streams.EnterAccessScope()) {
			if (_btreeStore.Tree.Count == 0 && _pagedListStore.Count > 0)
				RebuildBTree();
		}
	}

	// Removes the key that a slot last held from the tree, unless the key belongs to another slot by now. A reaped slot keeps its
	// last key in the paged list, and that key may have been added again elsewhere before the slot is used again
	private void RemoveKeyOf(long index)
		=> _btreeStore.Tree.Remove(new KeyValuePair<TKey, long>(_pagedListStore.Read(index), index));

	private void RebuildBTree() {
		using var _ = Streams.EnterAccessScope();
		_btreeStore.Tree.Clear();
		var Reserved = Streams.Header.ReservedStreams;
		for (var I = 0L; I < _pagedListStore.Count; I++) {
			if (Streams.FastReadStreamDescriptorTraits(I + Reserved).HasFlag(ClusteredStreamTraits.Reaped))
				continue;
			var Key = _pagedListStore.Read(I);
			_btreeStore.Tree.Add(Key, I);
		}
	}
}
