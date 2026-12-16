// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework;

/// <summary>
/// A single-stream <see cref="ClusteredStreamsAttachmentBase"/> that hosts a <see cref="StreamMappedBTreeLookup{TKey,TValue}"/>
/// on its reserved stream. This is the ILookup analog of <see cref="BTreeStorageAttachmentBase{TKey,TValue}"/>.
/// </summary>
/// <remarks>
/// The lookup's tree keeps the nodes it freed in the free list given to the constructor. A free list that is itself an attachment
/// of the same <see cref="ClusteredStreams"/>, such as a <see cref="StackStorageAttachment{TData}"/>, is stored with the lookup
/// and found again on reopen. It must be registered before this attachment, so that it is attached when the lookup opens.
/// Without a free list the tree forgets its freed nodes when the lookup is detached.
/// </remarks>
public abstract class BTreeLookupStorageAttachmentBase<TKey, TValue> : ClusteredStreamsAttachmentBase {
	private readonly IItemSerializer<TKey> _keySerializer;
	private readonly IItemSerializer<TValue> _valueSerializer;
	private readonly IComparer<TKey> _keyComparer;
	private readonly IStack<long> _freeList;
	private StreamMappedBTreeLookup<TKey, TValue> _lookup;

	public BTreeLookupStorageAttachmentBase(
		ClusteredStreams streams,
		string attachmentID,
		int order,
		IItemSerializer<TKey> keySerializer,
		IItemSerializer<TValue> valueSerializer,
		IComparer<TKey> keyComparer
	) : this(streams, attachmentID, keySerializer, valueSerializer, keyComparer, new BTreeSpec(BTreeType.BTreePlus, order)) {
	}

	/// <summary>
	/// Creates the attachment for a lookup over a tree of the given specification. The optional <paramref name="freeList"/> holds
	/// the nodes that tree freed, and the tree keeps them in memory when it is omitted.
	/// </summary>
	public BTreeLookupStorageAttachmentBase(
		ClusteredStreams streams,
		string attachmentID,
		IItemSerializer<TKey> keySerializer,
		IItemSerializer<TValue> valueSerializer,
		IComparer<TKey> keyComparer,
		BTreeSpec bTreeSpec,
		IStack<long> freeList = null
	) : base(streams, attachmentID) {
		Guard.ArgumentNotNull(bTreeSpec, nameof(bTreeSpec));
		Spec = bTreeSpec;
		Guard.ArgumentNotNull(keySerializer, nameof(keySerializer));
		Guard.ArgumentNotNull(valueSerializer, nameof(valueSerializer));
		Guard.ArgumentNotNull(keyComparer, nameof(keyComparer));
		_keySerializer = keySerializer;
		_valueSerializer = valueSerializer;
		_keyComparer = keyComparer;
		_freeList = freeList;
	}

	public BTreeSpec Spec { get; }

	protected StreamMappedBTreeLookup<TKey, TValue> BTreeLookup {
		get {
			CheckAttached();
			return _lookup;
		}
	}

	protected override void AttachInternal() {
		_lookup = new StreamMappedBTreeLookup<TKey, TValue>(
			Spec,
			AttachmentStream,
			_keySerializer,
			_valueSerializer,
			_keyComparer,
			Sphere10FrameworkDefaults.Endianness,
			_freeList
		);
	}

	protected override void DetachInternal() {
		_lookup?.Dispose();
		_lookup = null;
	}
}
