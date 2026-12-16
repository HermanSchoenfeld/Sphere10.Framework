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

namespace Sphere10.Framework.Tests.ObjectSpaces;

/// <summary>
/// Tests that the member indexes of an <see cref="ObjectSpace"/> store the free list of their trees. The nodes that deletes free
/// are taken by later saves after the space is closed and opened again, and a file space commits and rolls back a tree and its
/// free list together.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class StoredFreeListTests {
	private const int Order = 4;
	private const int Records = 300;
	private const int Survivors = 5;

	/// <summary>Verifies that saves in a reopened space take the nodes that deletes freed before, so no index tree grows.</summary>
	[Test]
	public void IndexTreesUseFreedNodesAfterAReopen([Values] BTreeType type, [Values] bool fileBacked, [Values] bool merkleized) {
		// Most records are deleted and the space is closed, which leaves each tree with many more free nodes than used ones
		using var storage = new Storage(type, fileBacked, merkleized);
		Dictionary<string, long> lengths;
		using (var space = storage.Open()) {
			SaveRecords(space, 0, Records);
			DeleteMostRecords(space);
			CompleteWrites(space);
			lengths = TreeLengths(space);
		}

		// Half as many new records need fewer nodes than were freed
		using var reopened = storage.Open();
		SaveRecords(reopened, Records, Records / 2);
		Assert.That(reopened.Count<Record>(), Is.EqualTo(Survivors + Records / 2));
		AssertTreesAreValid(reopened);
		Assert.That(TreeLengths(reopened), Is.EqualTo(lengths), "New nodes must come from the freed ones");
	}

	/// <summary>Verifies that a rollback brings back the free list that was committed with each tree, for freed nodes and for taken ones.</summary>
	[Test]
	public void RollbackRestoresEachFreeListWithItsTree([Values] BTreeType type, [Values] bool merkleized) {
		// The first commit holds trees without free nodes, so the nodes that the deletes free are unknown to them after the rollback
		using var storage = new Storage(type, true, merkleized);
		using var space = (FileObjectSpace)storage.Open();
		SaveRecords(space, 0, Records);
		space.Commit();
		DeleteMostRecords(space);
		space.Rollback();
		Assert.That(space.Count<Record>(), Is.EqualTo(Records));
		AssertTreesAreValid(space);

		// The second commit holds many free nodes, and the rollback gives back those that the uncommitted records took
		DeleteMostRecords(space);
		space.Commit();
		var lengths = TreeLengths(space);
		SaveRecords(space, Records, Records / 2);
		space.Rollback();
		Assert.That(space.Count<Record>(), Is.EqualTo(Survivors));
		AssertTreesAreValid(space);

		// The same records take the same nodes again, so no tree grows
		SaveRecords(space, Records, Records / 2);
		space.Commit();
		Assert.That(space.Count<Record>(), Is.EqualTo(Survivors + Records / 2));
		AssertTreesAreValid(space);
		Assert.That(TreeLengths(space), Is.EqualTo(lengths), "New nodes must come from the freed ones");
	}

	/// <summary>Verifies that each member index registers its paged list, its free list and its tree, in the order that places them in storage.</summary>
	[Test]
	public void EachIndexStoresItsFreeListBetweenItsPagedListAndItsTree() {
		// The names in brackets belong to the children of the composite index attachments
		using var storage = new Storage(BTreeType.BTree, false, false);
		using var space = storage.Open();
		using var access = space.EnterAccessScope();
		var streams = Objects(space).Streams;
		Assert.That(
			streams.Attachments.Keys.Where(name => name.EndsWith(']')),
			Is.EqualTo(new[] {
				"Id [Paged List]", "Id [Free List]", "Id [BTree]",
				"Code [Paged List]", "Code [Free List]", "Code [BTree Lookup]",
				"Group [Paged List]", "Group [Free List]", "Group [BTree Lookup]"
			})
		);

		// Each child has one reserved stream, and the recyclable slots of the dimension have one more
		Assert.That(streams.Header.ReservedStreams, Is.EqualTo(10));
	}

	/// <summary>Verifies that a dimension written without streams for the free lists, as earlier versions wrote it, is refused and not misread.</summary>
	[Test]
	public void DimensionWithoutFreeListStreamsIsRefused() {
		// Give the stored dimension the number of reserved streams that it had when each index took two
		using var storage = new Storage(BTreeType.BTree, false, false);
		using (var space = storage.Open())
			SaveRecords(space, 0, 1);
		using (var streams = ClusteredStreams.FromStream(storage.Memory, Sphere10FrameworkDefaults.Endianness, autoLoad: true)) {
			using var dimension = streams.OpenWrite(streams.Header.ReservedStreams);
			dimension.Position = ClusteredStreamsHeader.ReservedStreamsOffset;
			dimension.Write(EndianBitConverter.For(Sphere10FrameworkDefaults.Endianness).GetBytes(7L));
		}

		// The space names the difference and leaves the storage as it was, also when it is opened from its own metadata
		var bytes = storage.Memory.ToArray();
		const string difference = "7 reserved streams, expected 10";
		Assert.That(() => storage.Open(), Throws.InvalidOperationException.With.Message.Contains(difference));
		storage.Memory.Position = 0;
		Assert.That(
			() => ObjectSpace.TryOpenFromStream(storage.Memory, Sphere10FrameworkDefaults.Endianness, out _),
			Throws.InvalidOperationException.With.Message.Contains(difference)
		);
		Assert.That(storage.Memory.ToArray(), Is.EqualTo(bytes));
	}

	#region Auxiliary methods

	// Saves new records with consecutive ids, in groups of three
	private static void SaveRecords(ObjectSpace space, int first, int count) {
		// Each record has a code and a group that no record of another call has
		for (var id = first; id < first + count; id++)
			space.Save(new Record { Id = id, Code = $"code {id}", Group = id / 3 });
	}

	// Deletes all records but a few, which frees most nodes of every index tree
	private static void DeleteMostRecords(ObjectSpace space) {
		// The records with the lowest ids stay
		foreach (var record in space.GetAll<Record>().Where(record => record.Id >= Survivors).ToArray())
			space.Delete(record);
	}

	// Commits a file space, or writes what a memory space holds back
	private static void CompleteWrites(ObjectSpace space) {
		// A file keeps only what was committed
		if (space is FileObjectSpace file)
			file.Commit();
		else
			space.Flush();
	}

	// Returns the stream that holds the records and their indexes
	private static ObjectStream<Record> Objects(ObjectSpace space)
		=> ((ObjectSpace.Dimension<Record>)space.Dimensions.Single()).Container.ObjectStream;

	// Returns the length of the stream of each index tree, by the name of its attachment
	private static Dictionary<string, long> TreeLengths(ObjectSpace space) {
		// The identifier has a tree and the other indexes have a lookup over one
		var streams = Objects(space).Streams;
		using var access = streams.EnterAccessScope();
		return streams
			.Attachments
			.Values
			.Where(attachment => attachment is BTreeStorageAttachment<long, long> or BTreeLookupStorageAttachment<int, long>)
			.Cast<ClusteredStreamsAttachmentBase>()
			.ToDictionary(attachment => attachment.AttachmentID, attachment => streams.GetStreamDescriptor(attachment.BaseReservedStreamIndex).Size);
	}

	// Asserts that the nodes of each index tree are well formed and hold one entry for each record
	private static void AssertTreesAreValid(ObjectSpace space) {
		// A node taken from the free list while the tree still uses it would break the order or the count of the entries
		var streams = Objects(space).Streams;
		using var access = streams.EnterAccessScope();
		var attachments = streams.Attachments.Values;
		var tree = attachments.OfType<BTreeStorageAttachment<long, long>>().Single().Tree;
		Assert.That(tree.Validate(out var error), Is.True, error);
		Assert.That(tree.Count, Is.EqualTo(space.Count<Record>()));
		foreach (var lookup in attachments.OfType<BTreeLookupStorageAttachment<int, long>>()) {
			Assert.That(lookup.Validate(out error), Is.True, error);
			Assert.That(lookup.TotalCount, Is.EqualTo(space.Count<Record>()));
		}
	}

	#endregion

	#region Inner Types

	/// <summary>A record with one index of each kind that keeps its entries in a tree.</summary>
	public class Record {

		/// <summary>The identifier, whose unique index stores the key itself.</summary>
		public long Id { get; set; }

		/// <summary>A unique text, whose index stores a checksum because the text has no constant length.</summary>
		public string Code { get; set; }

		/// <summary>A number that several records share.</summary>
		public int Group { get; set; }
	}

	/// <summary>The memory stream or the file that a space is opened over, which outlives the space.</summary>
	private sealed class Storage : IDisposable {
		private readonly BTreeType _type;
		private readonly bool _merkleized;
		private readonly string _folder;

		/// <summary>Creates empty storage for spaces whose index trees are of the given type.</summary>
		public Storage(BTreeType type, bool fileBacked, bool merkleized) {
			// A file gets a folder of its own, which also holds the pages of its transaction
			_type = type;
			_merkleized = merkleized;
			if (fileBacked)
				_folder = Tools.FileSystem.GetTempEmptyDirectory(true);
			else
				Memory = new MemoryStream();
		}

		/// <summary>The bytes of a memory space, or null for a file space.</summary>
		public MemoryStream Memory { get; }

		/// <summary>Opens a space over the storage, with trees of a small order so that a few hundred records take many nodes.</summary>
		public ObjectSpace Open() {
			// Every space over the same storage is configured alike, and the storage describes itself
			var builder = new ObjectSpaceBuilder()
				.AutoLoad()
				.StoreMetaData()
				.WithIndexBTreeSpec(new BTreeSpec(_type, Order))
				.AddDimension<Record>(true)
					.WithIdentifier(record => record.Id)
					.WithUniqueIndexOn(record => record.Code)
					.WithIndexOn(record => record.Group)
					.Done();
			if (_merkleized)
				builder.Merkleized();
			return (Memory != null ? builder.UseMemoryStream(Memory) : builder.UseFile(Path.Combine(_folder, "app.db"))).Build();
		}

		/// <summary>Releases the memory stream, or deletes the folder of the file.</summary>
		public void Dispose() {
			// The spaces over the storage are closed before it
			Memory?.Dispose();
			if (_folder != null)
				Tools.FileSystem.DeleteDirectory(_folder);
		}
	}

	#endregion
}
