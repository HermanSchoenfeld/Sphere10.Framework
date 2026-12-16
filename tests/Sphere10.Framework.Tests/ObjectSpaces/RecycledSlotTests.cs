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
using System.Linq.Expressions;
using NUnit.Framework;

namespace Sphere10.Framework.Tests.ObjectSpaces;

/// <summary>
/// Tests that the member indexes of an <see cref="ObjectSpace"/> find each object after the objects changed places in recycled slots.
/// A deleted object leaves its keys in its slot, and the next object in that slot must not remove a key that another object has now.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class RecycledSlotTests {

	/// <summary>Verifies that an identifier, whose unique index stores the key itself, finds objects that changed places.</summary>
	[Test]
	public void IdentifierFindsObjectsThatChangedPlaces([Values] bool fileBacked, [Values] bool merkleized)
		=> AssertFindsObjectsThatChangedPlaces(fileBacked, merkleized, (space, record, slot) => AssertFinds(space, record, slot, item => item.Id, record.Id));

	/// <summary>Verifies that a unique index on a member of constant length finds objects that changed places.</summary>
	[Test]
	public void UniqueIndexFindsObjectsThatChangedPlaces([Values] bool fileBacked, [Values] bool merkleized)
		=> AssertFindsObjectsThatChangedPlaces(fileBacked, merkleized, (space, record, slot) => AssertFinds(space, record, slot, item => item.Number, record.Number));

	/// <summary>Verifies that a unique index on a text, which stores a checksum, finds objects that changed places.</summary>
	[Test]
	public void UniqueChecksumIndexFindsObjectsThatChangedPlaces([Values] bool fileBacked, [Values] bool merkleized)
		=> AssertFindsObjectsThatChangedPlaces(fileBacked, merkleized, (space, record, slot) => AssertFinds(space, record, slot, item => item.Code, record.Code));

	/// <summary>Verifies that the nonunique indexes, on a number and on a text, list the slots of objects that changed places and no others.</summary>
	[Test]
	public void NonuniqueIndexesListObjectsThatChangedPlaces([Values] bool fileBacked, [Values] bool merkleized)
		=> AssertFindsObjectsThatChangedPlaces(fileBacked, merkleized, (space, record, slot) => {
			// Each pair of records shares a group and a tag, and the pairs are in different slots after the change
			using var access = space.EnterAccessScope();
			var objects = Objects(space);
			var expected = space.GetAll<Record>().Where(item => item.Group == record.Group).Select(item => objects.GetUniqueIndexFor(x => x.Code).Values[item.Code]).ToArray();
			Assert.That(expected, Has.Length.EqualTo(2).And.Contains(slot));
			Assert.That(objects.GetIndexFor(item => item.Group).Values[record.Group], Is.EquivalentTo(expected));
			Assert.That(objects.GetIndexFor(item => item.Tag).Values[record.Tag], Is.EquivalentTo(expected));
		});

	/// <summary>Verifies that each unique index refuses a second object with the key of one that changed places.</summary>
	[Test]
	public void UniqueIndexesRefuseTheKeysOfObjectsThatChangedPlaces([Values(nameof(Record.Id), nameof(Record.Number), nameof(Record.Code))] string member, [Values] bool reopen) {
		// The copy has one key of the first record and is new otherwise
		using var storage = new Storage(false, false);
		var space = storage.Open();
		try {
			SaveDeleteAndSaveAgain(space, 2);
			if (reopen) {
				space.Dispose();
				space = storage.Open();
			}
			var copy = new Record(3);
			switch (member) {
				case nameof(Record.Id): copy.Id = 1; break;
				case nameof(Record.Number): copy.Number = new Record(1).Number; break;
				default: copy.Code = new Record(1).Code; break;
			}
			Assert.That(() => space.Save(copy), Throws.InvalidOperationException.With.Message.Contains($"'{member}'"));
		} finally {
			space.Dispose();
		}
	}

	/// <summary>Verifies that every index agrees with the objects while a few of them are saved, changed and deleted again and again.</summary>
	[Test]
	public void IndexesMatchTheObjectsWhileSlotsAreRecycled([Values] bool fileBacked, [Values] bool merkleized) {
		// So few identifiers meet their old slots again and again
		const int identifiers = 10;
		var random = new Random(31337);
		var expected = new Dictionary<long, long>();
		using var storage = new Storage(fileBacked, merkleized);
		for (var session = 0; session < 3; session++) {
			using var space = storage.Open();
			AssertIndexes(space, expected);
			for (var step = 0; step < 100; step++) {
				var id = random.Next(1, identifiers + 1);
				if (expected.ContainsKey(id)) {
					space.Delete(space.Get<Record, long>(item => item.Id, id));
					expected.Remove(id);
				} else
					expected.Add(id, space.Save(new Record(id)));
			}
			AssertIndexes(space, expected);
			CompleteWrites(space);
		}
	}

	#region Auxiliary methods

	// Saves records, deletes them, saves them again in the same order and asserts something of each one, at once and after a reopen
	private static void AssertFindsObjectsThatChangedPlaces(bool fileBacked, bool merkleized, Action<ObjectSpace, Record, long> assertRecord) {
		// The slot that was freed last is used first, so the records get the slots in the opposite order
		const int count = 4;
		using var storage = new Storage(fileBacked, merkleized);
		using (var space = storage.Open()) {
			var slots = SaveDeleteAndSaveAgain(space, count);
			Assert.That(slots, Is.EqualTo(new long[] { 3, 2, 1, 0 }));
			for (var id = 1; id <= count; id++)
				assertRecord(space, new Record(id), slots[id - 1]);
			CompleteWrites(space);
		}
		using var reopened = storage.Open();
		for (var id = 1; id <= count; id++)
			assertRecord(reopened, new Record(id), count - id);
	}

	// Saves records with consecutive identifiers from 1, deletes them, saves equal ones again and returns the slots of those
	private static long[] SaveDeleteAndSaveAgain(ObjectSpace space, int count) {
		// New instances stand for objects that the application builds anew
		var records = Enumerable.Range(1, count).Select(id => new Record(id)).ToArray();
		foreach (var record in records)
			space.Save(record);
		foreach (var record in records)
			space.Delete(record);
		return Enumerable.Range(1, count).Select(id => space.Save(new Record(id))).ToArray();
	}

	// Asserts that a unique index has the key of a record in the given slot and that the space returns the record for it
	private static void AssertFinds<TMember>(ObjectSpace space, Record record, long slot, Expression<Func<Record, TMember>> member, TMember key) {
		// The index is asked first, because the space finds an object that it has not saved without the index
		using var access = space.EnterAccessScope();
		Assert.That(Objects(space).GetUniqueIndexFor(member).Values.TryGetValue(key, out var found), Is.True, $"Key {key} must be in the index");
		Assert.That(found, Is.EqualTo(slot));
		Assert.That(space.Get(member, key).Id, Is.EqualTo(record.Id));
	}

	// Asserts that the space has exactly the expected records and that every index names the slot of each one
	private static void AssertIndexes(ObjectSpace space, Dictionary<long, long> expected) {
		// The expected slots are the ones that the saves returned
		using var access = space.EnterAccessScope();
		var objects = Objects(space);
		Assert.That(space.GetAll<Record>().Select(record => record.Id), Is.EquivalentTo(expected.Keys));
		Assert.That(objects.GetUniqueIndexFor(record => record.Id).Values, Is.EquivalentTo(expected));
		Assert.That(objects.GetUniqueIndexFor(record => record.Number).Values, Is.EquivalentTo(expected.ToDictionary(pair => new Record(pair.Key).Number, pair => pair.Value)));
		foreach (var (id, slot) in expected) {
			var record = new Record(id);
			var group = expected.Where(pair => new Record(pair.Key).Group == record.Group).Select(pair => pair.Value).ToArray();
			Assert.That(objects.GetUniqueIndexFor(item => item.Code).Values[record.Code], Is.EqualTo(slot));
			Assert.That(objects.GetIndexFor(item => item.Group).Values[record.Group], Is.EquivalentTo(group));
			Assert.That(objects.GetIndexFor(item => item.Tag).Values[record.Tag], Is.EquivalentTo(group));
		}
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

	#endregion

	#region Inner Types

	/// <summary>A record with one index of each kind, whose members all follow from its identifier.</summary>
	public class Record {

		public Record() {
		}

		/// <summary>Creates the record of an identifier. Records with consecutive identifiers share a group and a tag in pairs.</summary>
		public Record(long id) {
			Id = id;
			Number = (int)id * 10;
			Code = $"code {id}";
			Group = (int)(id + 1) / 2;
			Tag = $"tag {Group}";
		}

		/// <summary>The identifier, whose unique index stores the key itself.</summary>
		public long Id { get; set; }

		/// <summary>A unique number, whose index stores the key itself.</summary>
		public int Number { get; set; }

		/// <summary>A unique text, whose index stores a checksum because the text has no constant length.</summary>
		public string Code { get; set; }

		/// <summary>A number that two records share.</summary>
		public int Group { get; set; }

		/// <summary>A text that two records share.</summary>
		public string Tag { get; set; }
	}

	/// <summary>The memory stream or the folder that a space is opened over, which outlives the space.</summary>
	private sealed class Storage : IDisposable {
		private readonly TestTraits _traits;
		private readonly Disposables _disposables = new();
		private readonly Dictionary<string, object> _activationArgs = [];

		/// <summary>Creates empty storage.</summary>
		public Storage(bool fileBacked, bool merkleized) {
			// A file gets a folder of its own, which also holds the pages of its transaction
			_traits = (fileBacked ? TestTraits.FileMapped : TestTraits.MemoryMapped) | (merkleized ? TestTraits.Merklized : 0);
			if (fileBacked) {
				var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
				_disposables.Add(Tools.Scope.DeleteDirOnDispose(folder));
				_activationArgs["folder"] = folder;
			} else {
				var stream = new MemoryStream();
				_disposables.Add(stream);
				_activationArgs["stream"] = stream;
			}
		}

		/// <summary>Opens a space over the storage, configured alike each time.</summary>
		public ObjectSpace Open()
			=> TestsHelper.BuildObjectSpace(
				new ObjectSpaceBuilder()
					.AutoLoad()
					.AddDimension<Record>(true)
						.WithIdentifier(record => record.Id)
						.WithUniqueIndexOn(record => record.Number)
						.WithUniqueIndexOn(record => record.Code)
						.WithIndexOn(record => record.Group)
						.WithIndexOn(record => record.Tag)
						.Done(),
				_traits,
				_activationArgs
			);

		/// <summary>Releases the memory stream, or deletes the folder.</summary>
		public void Dispose() => _disposables.Dispose();
	}

	#endregion
}
