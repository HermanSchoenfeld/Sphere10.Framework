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
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Tests the free list of the stream-mapped B-trees, which holds the nodes a tree freed so that new nodes take their place
/// instead of extending the stream. A tree given a stored free list keeps its freed nodes across a close and reopen, and a
/// tree without one keeps them for as long as it is open. The same is tested for the lookup over a tree and for the tree and
/// lookup attachments of a <see cref="ClusteredStreams"/>, whose free list is a stack attachment registered before them.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class StreamMappedBTreeFreeListTests {
	private const int Order = 8;
	private const int Entries = 600;
	private const int Survivors = 6;
	private const string TreeName = "Tree";
	private const string FreeListName = "Tree [Free List]";

	#region Trees

	/// <summary>Verifies that a tree which freed most of its nodes uses them for new entries, so its stream does not grow.</summary>
	[TestCase(BTreeType.BTree, false, false)]
	[TestCase(BTreeType.BTree, true, false)]
	[TestCase(BTreeType.BTree, true, true)]
	[TestCase(BTreeType.BTreePlus, false, false)]
	[TestCase(BTreeType.BTreePlus, true, false)]
	[TestCase(BTreeType.BTreePlus, true, true)]
	public void TreeUsesFreedNodesAgain(BTreeType type, bool storedFreeList, bool reopen) {
		// A stored free list lives in a stream of its own, and a tree without one keeps its freed nodes in memory
		using var stream = new MemoryStream();
		using var freeListStream = new MemoryStream();
		var tree = OpenTree(type, stream, storedFreeList ? OpenFreeList(freeListStream) : null);
		FillThenFreeMostNodes(tree);
		var length = stream.Length;

		// Close the tree and open it again over the same two streams when the case asks for it
		if (reopen) {
			((IDisposable)tree).Dispose();
			tree = OpenTree(type, stream, OpenFreeList(freeListStream));
		}

		// Half the entries come back, which takes fewer nodes than were freed, so no node is added at the end of the stream
		AddHalfBack(tree);
		Assert.That(tree.Validate(out var error), Is.True, error);
		Assert.That(tree.Count, Is.EqualTo(Entries / 2));
		Assert.That(stream.Length, Is.EqualTo(length), "New nodes must come from the freed ones");
		((IDisposable)tree).Dispose();

		// A stored free list that gave nodes back still agrees with what the tree recorded, so the tree opens with it once more
		if (storedFreeList) {
			var last = OpenTree(type, stream, OpenFreeList(freeListStream));
			Assert.That(last.Count, Is.EqualTo(Entries / 2));
			((IDisposable)last).Dispose();
		}
	}

	/// <summary>Verifies that a new tree refuses a free list that already holds nodes, which can only be those of another tree.</summary>
	[TestCase(BTreeType.BTree)]
	[TestCase(BTreeType.BTreePlus)]
	public void NewTreeRefusesAFreeListThatHoldsNodes(BTreeType type) {
		// One node number is enough, and the refused tree must leave its stream as it found it
		using var stream = new MemoryStream();
		using var freeListStream = new MemoryStream();
		var freeList = OpenFreeList(freeListStream);
		freeList.Push(3);
		Assert.That(() => OpenTree(type, stream, freeList), Throws.ArgumentException);
		Assert.That(stream.Length, Is.Zero);
	}

	/// <summary>Verifies that an existing tree refuses a free list whose size differs from the number of nodes the tree freed.</summary>
	[TestCase(BTreeType.BTree)]
	[TestCase(BTreeType.BTreePlus)]
	public void ExistingTreeRefusesAFreeListOfAnotherSize(BTreeType type) {
		// Free most nodes of a tree with a stored free list, then close it
		using var stream = new MemoryStream();
		using var freeListStream = new MemoryStream();
		var freeList = OpenFreeList(freeListStream);
		var tree = OpenTree(type, stream, freeList);
		FillThenFreeMostNodes(tree);
		((IDisposable)tree).Dispose();

		// A list that lost one of those nodes no longer agrees with what the tree recorded, and an empty list is a tree's fresh start
		Assert.That(freeList.TryPop(out _), Is.True);
		Assert.That(() => OpenTree(type, stream, OpenFreeList(freeListStream)), Throws.TypeOf<InvalidDataFormatException>());
		freeList.Clear();
		var reopened = OpenTree(type, stream, OpenFreeList(freeListStream));
		Assert.That(reopened.Count, Is.EqualTo(Survivors));
		((IDisposable)reopened).Dispose();
	}

	/// <summary>Verifies that a tree refuses to write a new node where its free list names a node that its stream does not hold.</summary>
	[TestCase(BTreeType.BTree, false)]
	[TestCase(BTreeType.BTree, true)]
	[TestCase(BTreeType.BTreePlus, false)]
	[TestCase(BTreeType.BTreePlus, true)]
	public void TreeRefusesAFreedNodeOutsideItsStream(BTreeType type, bool beyondTheEnd) {
		// Free most nodes of a tree with a stored free list, then close it
		using var stream = new MemoryStream();
		using var freeListStream = new MemoryStream();
		var freeList = OpenFreeList(freeListStream);
		var tree = OpenTree(type, stream, freeList);
		FillThenFreeMostNodes(tree);
		((IDisposable)tree).Dispose();

		// A tree with one entry has one node, which gives the size of a node and so the number of nodes in the stream
		using var singleNodeStream = new MemoryStream();
		var singleNode = OpenTree(type, singleNodeStream, null);
		singleNode.Add(0, 0);
		((IDisposable)singleNode).Dispose();
		var nodes = (stream.Length - StreamMappedBTree<long, long>.HeaderSize) / (singleNodeStream.Length - StreamMappedBTree<long, long>.HeaderSize);

		// Replace the node that is taken next by the first number past the last node, or by the last number before the first
		var firstNode = type == BTreeType.BTreePlus ? 1 : 0;
		Assert.That(freeList.TryPop(out _), Is.True);
		freeList.Push(beyondTheEnd ? firstNode + nodes : firstNode - 1);

		// The list has the size the tree recorded, so the tree opens, and the first new node it needs is refused
		var reopened = OpenTree(type, stream, OpenFreeList(freeListStream));
		Assert.That(() => AddHalfBack(reopened), Throws.TypeOf<InvalidDataFormatException>());
	}

	/// <summary>Verifies that clearing a tree empties its free list too, since the shortened stream holds none of those nodes.</summary>
	[TestCase(BTreeType.BTree)]
	[TestCase(BTreeType.BTreePlus)]
	public void ClearingATreeEmptiesItsFreeList(BTreeType type) {
		// Free most nodes of a tree with a stored free list, then clear it
		using var stream = new MemoryStream();
		using var freeListStream = new MemoryStream();
		var freeList = OpenFreeList(freeListStream);
		var tree = OpenTree(type, stream, freeList);
		FillThenFreeMostNodes(tree);
		Assert.That(freeList.Count, Is.GreaterThan(0));
		tree.Clear();
		Assert.That(freeList.Count, Is.Zero);
		Assert.That(stream.Length, Is.EqualTo(StreamMappedBTree<long, long>.HeaderSize));

		// The cleared tree frees nodes again, counted from none, so it opens with its free list afterwards
		FillThenFreeMostNodes(tree);
		((IDisposable)tree).Dispose();
		var reopened = OpenTree(type, stream, OpenFreeList(freeListStream));
		Assert.That(reopened.Validate(out var error), Is.True, error);
		Assert.That(reopened.Count, Is.EqualTo(Survivors));
		((IDisposable)reopened).Dispose();
	}

	#endregion

	#region Lookups

	/// <summary>Verifies that a lookup, which keeps its entries in one tree of either type, uses that tree's freed nodes again.</summary>
	[TestCase(BTreeType.BTree, false, false)]
	[TestCase(BTreeType.BTree, true, false)]
	[TestCase(BTreeType.BTree, true, true)]
	[TestCase(BTreeType.BTreePlus, false, false)]
	[TestCase(BTreeType.BTreePlus, true, false)]
	[TestCase(BTreeType.BTreePlus, true, true)]
	public void LookupUsesFreedNodesAgain(BTreeType type, bool storedFreeList, bool reopen) {
		// A stored free list lives in a stream of its own, and a lookup without one keeps its freed nodes in memory
		using var stream = new MemoryStream();
		using var freeListStream = new MemoryStream();
		var lookup = OpenLookup(type, stream, storedFreeList ? OpenFreeList(freeListStream) : null);
		FillThenFreeMostNodes(lookup);
		var length = stream.Length;

		// Close the lookup and open it again over the same two streams when the case asks for it
		if (reopen) {
			lookup.Dispose();
			lookup = OpenLookup(type, stream, OpenFreeList(freeListStream));
		}

		// Half the entries come back, which takes fewer nodes than were freed, so no node is added at the end of the stream
		AddHalfBack(lookup);
		Assert.That(lookup.Validate(out var error), Is.True, error);
		Assert.That(lookup.TotalCount, Is.EqualTo(Entries / 2));
		Assert.That(stream.Length, Is.EqualTo(length), "New nodes must come from the freed ones");
		lookup.Dispose();
	}

	#endregion

	#region Attachments

	/// <summary>
	/// Verifies that a tree attachment whose free list is a stack attachment of the same container uses its freed nodes again
	/// after the container is closed and opened, and that the container can detach the free list before the tree.
	/// </summary>
	[TestCase(BTreeType.BTree)]
	[TestCase(BTreeType.BTreePlus)]
	public void TreeAttachmentUsesFreedNodesAgainAfterAReopen(BTreeType type) {
		// Free most nodes of the tree, then close the container, which detaches the free list first as it was registered first
		using var stream = new MemoryStream();
		long length;
		using (var streams = new ClusteredStreams(stream, 256, reservedStreams: 2)) {
			var tree = AttachTree(streams, type);
			FillThenFreeMostNodes(tree);
			using (streams.EnterAccessScope())
				length = StreamOf(tree).Length;
		}

		// Half the entries come back in a new container over the same bytes, and the tree's stream is no longer than before
		using var reopenedStreams = new ClusteredStreams(stream, 256, reservedStreams: 2);
		var reopened = AttachTree(reopenedStreams, type);
		AddHalfBack(reopened);
		Assert.That(reopened.Count, Is.EqualTo(Entries / 2));
		using (reopenedStreams.EnterAccessScope()) {
			Assert.That(reopened.Tree.Validate(out var error), Is.True, error);
			Assert.That(StreamOf(reopened).Length, Is.EqualTo(length), "New nodes must come from the freed ones");
		}
	}

	/// <summary>Verifies the same for a lookup attachment whose free list is a stack attachment of the same container.</summary>
	[TestCase(BTreeType.BTree)]
	[TestCase(BTreeType.BTreePlus)]
	public void LookupAttachmentUsesFreedNodesAgainAfterAReopen(BTreeType type) {
		// Free most nodes of the lookup's tree, then close the container
		using var stream = new MemoryStream();
		long length;
		using (var streams = new ClusteredStreams(stream, 256, reservedStreams: 2)) {
			var lookup = AttachLookup(streams, type);
			FillThenFreeMostNodes(lookup);
			using (streams.EnterAccessScope())
				length = lookup.BTreeLookup.Stream.Length;
		}

		// Half the entries come back in a new container over the same bytes, and the tree's stream is no longer than before
		using var reopenedStreams = new ClusteredStreams(stream, 256, reservedStreams: 2);
		var reopened = AttachLookup(reopenedStreams, type);
		AddHalfBack(reopened);
		Assert.That(reopened.Validate(out var error), Is.True, error);
		Assert.That(reopened.TotalCount, Is.EqualTo(Entries / 2));
		using (reopenedStreams.EnterAccessScope())
			Assert.That(reopened.BTreeLookup.Stream.Length, Is.EqualTo(length), "New nodes must come from the freed ones");
	}

	#endregion

	#region Auxiliary methods

	// Creates a tree of the given type in an empty stream, or opens the one the stream already holds
	private static BTreeBase<long, long> OpenTree(BTreeType type, Stream stream, IStack<long> freeList)
		=> type == BTreeType.BTreePlus
			? new StreamMappedBTreePlus<long, long>(Order, stream, PrimitiveSerializer<long>.Instance, PrimitiveSerializer<long>.Instance, freeList: freeList)
			: new StreamMappedBTree<long, long>(Order, stream, PrimitiveSerializer<long>.Instance, PrimitiveSerializer<long>.Instance, freeList: freeList);

	// Creates a lookup over a tree of the given type in an empty stream, or opens the one the stream already holds
	private static StreamMappedBTreeLookup<long, long> OpenLookup(BTreeType type, Stream stream, IStack<long> freeList)
		=> new(new BTreeSpec(type, Order), stream, PrimitiveSerializer<long>.Instance, PrimitiveSerializer<long>.Instance, Comparer<long>.Default, freeList: freeList);

	// Opens the stack of node numbers that the stream holds, which is how a free list is kept beside its tree
	private static IStack<long> OpenFreeList(Stream stream)
		=> new StackAdapter<long>(new StreamPagedList<long>(PrimitiveSerializer<long>.Instance, stream, includeListHeader: false, autoLoad: true));

	// Registers a free list and then the tree that uses it with the container, and loads the container
	private static BTreeStorageAttachment<long, long> AttachTree(ClusteredStreams streams, BTreeType type) {
		// The free list comes first, so that it is attached by the time the tree opens
		var freeList = new StackStorageAttachment<long>(streams, FreeListName, PrimitiveSerializer<long>.Instance);
		var tree = new BTreeStorageAttachment<long, long>(
			streams,
			TreeName,
			PrimitiveSerializer<long>.Instance,
			PrimitiveSerializer<long>.Instance,
			Comparer<long>.Default,
			new BTreeSpec(type, Order),
			freeList
		);
		streams.RegisterAttachment(freeList);
		streams.RegisterAttachment(tree);
		streams.Load();
		return tree;
	}

	// Registers a free list and then the lookup that uses it with the container, and loads the container
	private static BTreeLookupStorageAttachment<long, long> AttachLookup(ClusteredStreams streams, BTreeType type) {
		// The free list comes first, so that it is attached by the time the lookup opens
		var freeList = new StackStorageAttachment<long>(streams, FreeListName, PrimitiveSerializer<long>.Instance);
		var lookup = new BTreeLookupStorageAttachment<long, long>(
			streams,
			TreeName,
			PrimitiveSerializer<long>.Instance,
			PrimitiveSerializer<long>.Instance,
			Comparer<long>.Default,
			new BTreeSpec(type, Order),
			freeList
		);
		streams.RegisterAttachment(freeList);
		streams.RegisterAttachment(lookup);
		streams.Load();
		return lookup;
	}

	// Returns the stream that holds the nodes of an attachment's tree
	private static Stream StreamOf(BTreeStorageAttachment<long, long> attachment)
		=> attachment.Tree is StreamMappedBTreePlus<long, long> plus ? plus.Stream : attachment.BTree.Stream;

	// Fills a tree of a small order, then removes all but a few entries so that most of its nodes are freed
	private static void FillThenFreeMostNodes(IDictionary<long, long> tree) {
		// Keys are added and removed in ascending order
		for (var key = 0L; key < Entries; key++)
			tree.Add(key, key);
		for (var key = (long)Survivors; key < Entries; key++)
			Assert.That(tree.Remove(key), Is.True);
	}

	// Fills a lookup with three values under each key, then removes all but two keys so that most of its nodes are freed
	private static void FillThenFreeMostNodes(IBTreeLookup<long, long> lookup) {
		// Values are added and removed in ascending order
		for (var value = 0L; value < Entries; value++)
			lookup.Add(value / 3, value);
		for (var value = (long)Survivors; value < Entries; value++)
			Assert.That(lookup.Remove(value / 3, value), Is.True);
	}

	// Adds entries to a tree that kept the survivors until it holds half of what it was filled with
	private static void AddHalfBack(IDictionary<long, long> tree) {
		// The keys continue where the survivors end
		for (var key = (long)Survivors; key < Entries / 2; key++)
			tree.Add(key, key);
	}

	// Adds entries to a lookup that kept the survivors until it holds half of what it was filled with
	private static void AddHalfBack(IBTreeLookup<long, long> lookup) {
		// The values continue where the survivors end
		for (var value = (long)Survivors; value < Entries / 2; value++)
			lookup.Add(value / 3, value);
	}

	#endregion
}
