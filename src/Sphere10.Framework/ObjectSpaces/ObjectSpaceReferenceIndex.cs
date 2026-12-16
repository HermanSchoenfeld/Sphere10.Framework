// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework;

/// <summary>
/// A stored lookup from one object of an <see cref="ObjectSpace"/> to many of its objects, each identified by its
/// <see cref="ObjectSpaceObjectReference"/>. An ObjectSpace with garbage collection has two. The one named
/// <see cref="OutReferencesName"/> maps an object to the objects it references, and the one named <see cref="InReferencesName"/>
/// maps an object to the objects that reference it. One lookup therefore answers what an object keeps alive, and one lookup
/// answers whether anything still keeps an object alive.
/// </summary>
/// <remarks>
/// Each index is a <see cref="CompositeStorageAttachmentBase"/> of a B-tree lookup and the free list of its tree, on two reserved
/// streams of the space's own container, beside the dimension streams and in no dimension. It is written inside the transaction
/// of a file space and is found again when a space is reopened, including the nodes that its tree freed. The ObjectSpace writes
/// every reference to both indexes, so each is always the inverse of the other, and the out-references of an object are exactly
/// the pointers in that object's stored bytes. Access is expected inside the space's access scope.
/// </remarks>
internal sealed class ObjectSpaceReferenceIndex : CompositeStorageAttachmentBase, ILookup<ObjectSpaceObjectReference, ObjectSpaceObjectReference> {

	/// <summary>The attachment name of the index from an object to the objects that reference it.</summary>
	internal const string InReferencesName = "InReferences";

	/// <summary>The attachment name of the index from an object to the objects it references.</summary>
	internal const string OutReferencesName = "OutReferences";

	/// <summary>
	/// The number of reserved streams that the two indexes of an ObjectSpace with garbage collection take, which is one for the
	/// tree of each and one for that tree's free list.
	/// </summary>
	internal const int ReservedStreamsPerObjectSpace = 4;

	// The node layout of the tree is fixed here, because a stored tree can only be reopened with the order it was written with
	private const int BTreeOrder = 256;

	private readonly BTreeLookupStorageAttachment<ObjectSpaceObjectReference, ObjectSpaceObjectReference> _lookupStore;

	/// <summary>
	/// Creates the index named <paramref name="attachmentID"/> for <paramref name="streams"/>, with the 10-byte reference as key
	/// and as value. It takes the first two reserved streams that the attachments registered before it leave free.
	/// </summary>
	public ObjectSpaceReferenceIndex(ClusteredStreams streams, string attachmentID)
		: this(
			streams,
			attachmentID,
			new StackStorageAttachment<long>(streams, attachmentID + Sphere10FrameworkDefaults.FreeListAttachmentNameSuffix, PrimitiveSerializer<long>.Instance)
		) {
	}

	// Creates the lookup with the free list, which is both a child of this attachment and the free list of the lookup's tree
	private ObjectSpaceReferenceIndex(ClusteredStreams streams, string attachmentID, StackStorageAttachment<long> freeListStore)
		: this(
			streams,
			attachmentID,
			freeListStore,
			new BTreeLookupStorageAttachment<ObjectSpaceObjectReference, ObjectSpaceObjectReference>(
				streams,
				attachmentID + Sphere10FrameworkDefaults.BTreeLookupAttachmentNameSuffix,
				ObjectSpaceObjectReferenceSerializer.Instance,
				ObjectSpaceObjectReferenceSerializer.Instance,
				Comparer<ObjectSpaceObjectReference>.Default,
				new BTreeSpec(BTreeType.BTreePlus, BTreeOrder),
				freeListStore
			)
		) {
	}

	// Registers the children. The free list comes before the lookup, so that it is attached by the time the lookup's tree opens
	private ObjectSpaceReferenceIndex(
		ClusteredStreams streams,
		string attachmentID,
		StackStorageAttachment<long> freeListStore,
		BTreeLookupStorageAttachment<ObjectSpaceObjectReference, ObjectSpaceObjectReference> lookupStore
	)
		: base(streams, attachmentID, freeListStore, lookupStore)
		=> _lookupStore = lookupStore;

	/// <summary>The number of objects that have a row.</summary>
	public int Count => _lookupStore.Count;

	/// <summary>The objects in the row of <paramref name="key"/>, or none when it has no row.</summary>
	public IEnumerable<ObjectSpaceObjectReference> this[ObjectSpaceObjectReference key] => _lookupStore[key];

	/// <summary>Returns whether <paramref name="key"/> has a row, which it has while the row holds at least one object.</summary>
	public bool Contains(ObjectSpaceObjectReference key) => _lookupStore.Contains(key);

	/// <summary>Adds <paramref name="value"/> to the row of <paramref name="key"/>.</summary>
	public void Add(ObjectSpaceObjectReference key, ObjectSpaceObjectReference value) => _lookupStore.Add(key, value);

	/// <summary>Removes <paramref name="value"/> from the row of <paramref name="key"/> and returns whether it was there.</summary>
	public bool Remove(ObjectSpaceObjectReference key, ObjectSpaceObjectReference value) => _lookupStore.Remove(key, value);

	/// <summary>Removes the row of <paramref name="key"/>.</summary>
	public void RemoveAll(ObjectSpaceObjectReference key) => _lookupStore.RemoveAll(key);

	/// <summary>Removes every row, and the free nodes with them.</summary>
	public void Clear() => _lookupStore.Clear();

	/// <summary>Enumerates the rows in the order of their keys.</summary>
	public IEnumerator<IGrouping<ObjectSpaceObjectReference, ObjectSpaceObjectReference>> GetEnumerator() => _lookupStore.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
