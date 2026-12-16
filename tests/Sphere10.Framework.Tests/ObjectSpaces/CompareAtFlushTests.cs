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
using System.Runtime.CompilerServices;
using NUnit.Framework;
using Sphere10.Framework;

namespace Sphere10.Framework.Tests.ObjectSpaces;

/// <summary>
/// Tests for the <see cref="ObjectSpaceTraits.CompareAtFlush"/> trait, under which a flush finds the objects to save by comparing
/// each tracked object with the hash taken when it was loaded or last saved. The model classes are plain classes without a dirty flag.
/// Every test runs over a file space, with and without garbage collection, and reads its result from the file after reopening it.
/// </summary>
[TestFixture]
[Category("StorageIntegration")]
[Parallelizable(ParallelScope.Children)]
public class CompareAtFlushTests {

	/// <summary>Every kind of change to a loaded object, with and without garbage collection.</summary>
	public static IEnumerable<TestCaseData> ChangeCases {
		get {
			// Each change is made to an owner that was stored with two tags, three scores and a part
			var changes = new (string Name, Action<FileObjectSpace, PlainOwner> Change, Action<PlainOwner> Verify)[] {
				("a property", (_, owner) => owner.Number = 7, owner => Assert.That(owner.Number, Is.EqualTo(7))),
				("a field", (_, owner) => owner.Note = "changed", owner => Assert.That(owner.Note, Is.EqualTo("changed"))),
				("a list Add", (_, owner) => owner.Tags.Add("c"), owner => Assert.That(owner.Tags, Is.EqualTo(new[] { "a", "b", "c" }))),
				("an array element", (_, owner) => owner.Scores[1] = 9, owner => Assert.That(owner.Scores, Is.EqualTo(new[] { 1, 9, 3 }))),
				("a member of an inline nested object", (_, owner) => owner.Part.Text = "changed", owner => Assert.That(owner.Part.Text, Is.EqualTo("changed"))),
				(
					"a reference to an object from New",
					(space, owner) => {
						owner.Target = space.New<PlainTarget>();
						owner.Target.Key = "made by the space";
					},
					owner => Assert.That(owner.Target.Key, Is.EqualTo("made by the space"))
				),
				(
					"a reference to an object made with new",
					(_, owner) => owner.Target = new PlainTarget { Key = "made with new" },
					owner => Assert.That(owner.Target.Key, Is.EqualTo("made with new"))
				)
			};
			foreach (var garbageCollection in new[] { false, true })
				foreach (var change in changes)
					yield return new TestCaseData(garbageCollection, change.Change, change.Verify)
						.SetArgDisplayNames(change.Name, garbageCollection ? "with garbage collection" : "without garbage collection");
		}
	}

	[Test]
	[TestCaseSource(nameof(ChangeCases))]
	public void Change_ToALoadedObject_IsStoredByTheCommit(bool garbageCollection, Action<FileObjectSpace, PlainOwner> change, Action<PlainOwner> verify) {
		// A stored owner, in a file that outlives each space opened over it
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, garbageCollection)) {
			StoreOwner(space);
			space.Commit();
		}

		// The change, made to the owner as a later session loads it. Nothing is saved or marked by hand
		using (var space = Open(folder, garbageCollection)) {
			change(space, space.Get<PlainOwner>(0));
			space.Commit();
		}

		// The file holds the change, and the rest of the owner as it was
		using (var space = Open(folder, garbageCollection)) {
			var owner = space.Get<PlainOwner>(0);
			verify(owner);
			Assert.That(owner.Name, Is.EqualTo("alpha"));
			Assert.That(space.Count<PlainOwner>(), Is.EqualTo(1));
		}
	}

	[Test]
	public void UnchangedObject_IsNotWritten([Values] bool garbageCollection) {
		// A stored owner that references a stored target
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, garbageCollection)) {
			StoreOwner(space).Target = space.New<PlainTarget>();
			space.Commit();
		}

		// Both are loaded and read, and the commit that follows writes neither
		using (var space = Open(folder, garbageCollection)) {
			var writes = CountWrites(space);
			var owner = space.Get<PlainOwner>(0);
			Assert.That(owner.Tags, Has.Count.EqualTo(2));
			Assert.That(space.Get<PlainTarget>(0), Is.Not.Null);
			space.Commit();
			Assert.That(writes(), Is.Zero);
		}
	}

	[Test]
	public void UnchangedObjects_ThatReferenceEachOther_AreNotWritten() {
		// A stored owner and a stored target that point at each other
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, true)) {
			var stored = StoreOwner(space);
			stored.Target = new PlainTarget { Key = "points back", Owner = stored };
			space.Commit();
		}

		// Reading the owner reads the target inside it, before the owner itself is tracked. Neither is written by the commit
		using (var space = Open(folder, true)) {
			var writes = CountWrites(space);
			var owner = space.Get<PlainOwner>(0);
			Assert.That(owner.Target.Owner, Is.SameAs(owner));
			space.Commit();
			Assert.That(writes(), Is.Zero);
		}
	}

	[Test]
	public void NewObjects_ThatReferenceEachOther_AreEachWrittenOnceMore_AndNotAgainByTheNextCommit() {
		// Two targets made with new that point at each other, under a stored owner
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = Open(folder, true);
		var owner = StoreOwner(space);
		space.Commit();
		var first = new PlainTarget { Key = "first" };
		first.Next = new PlainTarget { Key = "second", Next = first };
		owner.Target = first;
		space.Commit();

		// The one stored before its target had a slot was written again with the slot, and its baseline is of that second write
		var writes = CountWrites(space);
		space.Commit();
		Assert.That(writes(), Is.Zero);
		Assert.That(space.Count<PlainTarget>(), Is.EqualTo(2));
	}

	[Test]
	public void ChangedObject_IsWrittenOnce_AndNotAgainByTheNextCommit([Values] bool garbageCollection) {
		// A stored owner
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = Open(folder, garbageCollection);
		var owner = StoreOwner(space);
		space.Commit();

		// A change is written by the commit after it
		var writes = CountWrites(space);
		owner.Tags.Add("c");
		space.Commit();
		Assert.That(writes(), Is.EqualTo(1));

		// The save took a new baseline, so a commit without a change writes nothing more
		space.Commit();
		Assert.That(writes(), Is.EqualTo(1));
	}

	[Test]
	public void NewObject_WithoutADirtyFlag_IsStoredByTheCommit([Values] bool garbageCollection) {
		// Two objects made by the space and never saved by hand
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, garbageCollection)) {
			StoreOwner(space);
			space.New<PlainOwner>().Name = "beta";
			space.Commit();
		}

		// Both are in the file
		using (var space = Open(folder, garbageCollection))
			Assert.That(space.GetAll<PlainOwner>().Select(owner => owner.Name), Is.EquivalentTo(new[] { "alpha", "beta" }));
	}

	[Test]
	public void ObjectMadeWithNew_ThatAStoredObjectReferences_BecomesAnObjectOfItsDimension() {
		// A stored owner comes to reference a target that the space has never seen
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, true)) {
			StoreOwner(space);
			space.Commit();
			space.Get<PlainOwner>(0).Target = new PlainTarget { Key = "made with new" };
			space.Commit();
		}

		// The target is an object of its own dimension, which the owner points at
		using (var space = Open(folder, true)) {
			Assert.That(space.Count<PlainTarget>(), Is.EqualTo(1));
			Assert.That(space.Get<PlainOwner>(0).Target, Is.SameAs(space.Get<PlainTarget>(0)));
			Assert.That(space.Get<PlainTarget>(0).Key, Is.EqualTo("made with new"));
		}
	}

	[Test]
	public void ObjectsMadeWithNew_ThatReferenceEachOther_AreStored() {
		// A chain of two unknown targets that ends at the owner it starts from
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, true)) {
			var owner = StoreOwner(space);
			space.Commit();
			owner.Target = new PlainTarget { Key = "first", Next = new PlainTarget { Key = "second", Owner = owner } };
			space.Commit();
		}

		// Every pointer of the cycle reads back as the object it named
		using (var space = Open(folder, true)) {
			var owner = space.Get<PlainOwner>(0);
			Assert.That(space.Count<PlainTarget>(), Is.EqualTo(2));
			Assert.That(owner.Target.Key, Is.EqualTo("first"));
			Assert.That(owner.Target.Next.Key, Is.EqualTo("second"));
			Assert.That(owner.Target.Next.Owner, Is.SameAs(owner));
		}
	}

	[Test]
	public void ChangeToAReferencedObject_IsStored_AndItsOwnerIsNotWritten() {
		// An owner that points at a target, both stored
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, true)) {
			StoreOwner(space).Target = new PlainTarget { Key = "before" };
			space.Commit();
		}

		// The target changes through the owner. Only the target is written, since the owner holds the same pointer as before
		using (var space = Open(folder, true)) {
			var written = new List<object>();
			foreach (var dimension in space.Dimensions)
				dimension.Container.ObjectStream.PostItemOperation += (_, item, operation) => {
					if (operation != ObjectStreamOperationType.Read)
						written.Add(item);
				};
			var owner = space.Get<PlainOwner>(0);
			owner.Target.Key = "after";
			space.Commit();
			Assert.That(written, Is.EqualTo(new object[] { owner.Target }));
		}

		// The file holds the change
		using (var space = Open(folder, true))
			Assert.That(space.Get<PlainOwner>(0).Target.Key, Is.EqualTo("after"));
	}

	[Test]
	public void ReferenceSetToNull_IsStored_AndTheTargetIsCollected() {
		// An owner that points at a target, both stored
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, true)) {
			StoreOwner(space).Target = new PlainTarget { Key = "kept alive by the owner" };
			space.Commit();
		}

		// The owner lets go of it
		using (var space = Open(folder, true)) {
			space.Get<PlainOwner>(0).Target = null;
			space.Commit();
		}

		// The pointer is gone and the target, which nothing else references, with it
		using (var space = Open(folder, true)) {
			Assert.That(space.Get<PlainOwner>(0).Target, Is.Null);
			Assert.That(space.Count<PlainTarget>(), Is.Zero);
		}
	}

	[Test]
	public void ReferenceReplacedByAnObjectMadeWithNew_IsStored_AndTheFormerTargetIsCollected() {
		// An owner that points at the target in the first slot of its dimension
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, true)) {
			StoreOwner(space).Target = new PlainTarget { Key = "former" };
			space.Commit();
		}

		// An unknown target takes its place. It is hashed as a pointer at no object, so it cannot be mistaken for the former one
		using (var space = Open(folder, true)) {
			space.Get<PlainOwner>(0).Target = new PlainTarget { Key = "replacement" };
			space.Commit();
		}

		// The owner points at the replacement, and the former target is gone
		using (var space = Open(folder, true)) {
			Assert.That(space.Get<PlainOwner>(0).Target.Key, Is.EqualTo("replacement"));
			Assert.That(space.GetAll<PlainTarget>().Select(target => target.Key), Is.EqualTo(new[] { "replacement" }));
		}
	}

	[Test]
	public void Comparison_OfAnObjectThatReferencesAnUnknownObject_ReadsOnly() {
		// A stored owner that has come to reference a target the space has never seen
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = Open(folder, true);
		var owner = StoreOwner(space);
		space.Commit();
		owner.Target = new PlainTarget { Key = "unknown" };

		// The owner is serialized twice with the context a comparison uses, through the serializer its dimension stores it with
		var serializer = space.Dimensions.Single(dimension => dimension.Definition.ObjectType == typeof(PlainOwner)).Container.ObjectStream.ItemSerializer;
		var serializations = new List<byte[]>();
		for (var pass = 0; pass < 2; pass++) {
			using var stream = new MemoryStream();
			using var writer = new EndianBinaryWriter(EndianBitConverter.Little, stream);
			using var context = new ObjectSpaceComparisonContext(space, owner);
			serializer.PackedSerialize(owner, writer, context);
			writer.Flush();
			serializations.Add(stream.ToArray());
		}

		// Both passes wrote the same bytes, and the space still does not know the target. Only a save accepts it
		Assert.That(serializations[1], Is.EqualTo(serializations[0]));
		Assert.That(space.Count<PlainTarget>(), Is.Zero);
		space.Commit();
		Assert.That(space.Count<PlainTarget>(), Is.EqualTo(1));
	}

	[Test]
	public void DeletedObject_IsNoLongerReferencedByTheSpace([Values] bool garbageCollection) {
		// A stored owner that only the space can still reach, which is then deleted
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = Open(folder, garbageCollection);
		var deleted = StoreDeleteAndForget(space);

		// Nothing of the object is kept, its baseline included, so the collector frees it
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		Assert.That(deleted.IsAlive, Is.False);
	}

	[Test]
	public void DeletedObject_ThatATrackedObjectStillReferences_IsStoredAgainAsANewObject() {
		// An owner that points at a target, both stored and still in memory
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = Open(folder, true);
		var owner = StoreOwner(space);
		owner.Target = new PlainTarget { Key = "deleted by hand" };
		space.Commit();

		// The target is deleted while the owner keeps its reference. The space no longer knows the target, so the owner's next
		// save takes it for a new object
		space.Delete(owner.Target);
		space.Commit();
		Assert.That(space.GetAll<PlainTarget>().Single(), Is.SameAs(owner.Target));
	}

	[Test]
	public void SetDirtyFlag_SavesAnObject_WhoseBytesDidNotChange([Values] bool garbageCollection) {
		// A stored object of a dimension that has a dirty flag
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var traits = ObjectSpaceTraits.AutoSave | ObjectSpaceTraits.CompareAtFlush | (garbageCollection ? ObjectSpaceTraits.GarbageCollect : ObjectSpaceTraits.None);
		using var space = OpenFlagged(folder, traits);
		var flagged = space.New<FlaggedOwner>();
		flagged.Name = "alpha";
		space.Commit();

		// The flag alone has the commit write it, and the save clears the flag
		var writes = CountWrites(space);
		flagged.Dirty = true;
		space.Commit();
		Assert.That(writes(), Is.EqualTo(1));
		Assert.That(flagged.Dirty, Is.False);
	}

	[Test]
	public void ClearDirtyFlag_DoesNotHideAChange([Values] bool garbageCollection) {
		// A stored object of a dimension that has a dirty flag, which nothing sets
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var traits = ObjectSpaceTraits.AutoSave | ObjectSpaceTraits.CompareAtFlush | (garbageCollection ? ObjectSpaceTraits.GarbageCollect : ObjectSpaceTraits.None);
		using (var space = OpenFlagged(folder, traits)) {
			space.New<FlaggedOwner>().Name = "alpha";
			space.Commit();
			space.Get<FlaggedOwner>(0).Name = "beta";
			space.Commit();
		}

		// The comparison found the change
		using (var space = OpenFlagged(folder, traits))
			Assert.That(space.Get<FlaggedOwner>(0).Name, Is.EqualTo("beta"));
	}

	[Test]
	public void Rollback_DiscardsAChange_AndTheNextCommitWritesNothing([Values] bool garbageCollection) {
		// A stored owner
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = Open(folder, garbageCollection);
		StoreOwner(space);
		space.Commit();

		// A change that is rolled back belongs to an instance the space has let go of
		space.Get<PlainOwner>(0).Tags.Add("c");
		space.Rollback();
		var writes = CountWrites(space);
		Assert.That(space.Get<PlainOwner>(0).Tags, Is.EqualTo(new[] { "a", "b" }));
		space.Commit();
		Assert.That(writes(), Is.Zero);
	}

	[Test]
	public void Definition_WithAutoSaveAndComparison_NeedsNoDirtyFlag() {
		// The same dimensions are refused when a flush goes by dirty flags alone
		Assert.That(() => PlainBuilder(false).AutoSave().CompareAtFlush().BuildDefinition(), Throws.Nothing);
		Assert.That(() => PlainBuilder(false).AutoSave().BuildDefinition(), Throws.Exception.With.Message.Contains("does not support change tracking"));
	}

	[Test]
	public void Definition_WithComparisonAndNoAutoSave_IsRefused()
		=> Assert.That(() => PlainBuilder(false).CompareAtFlush().BuildDefinition(), Throws.Exception.With.Message.Contains("requires AutoSave"));

	[Test]
	public void StorageWithMetaData_OpensWithAndWithoutTheTrait([Values] bool createdWithTheTrait) {
		// The header of a space with metadata records its traits, and a space opened over it must match them
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var plain = ObjectSpaceTraits.AutoSave | ObjectSpaceTraits.MetaData;
		var comparing = plain | ObjectSpaceTraits.CompareAtFlush;
		using (var space = OpenFlagged(folder, createdWithTheTrait ? comparing : plain)) {
			space.New<FlaggedOwner>().Name = "alpha";
			space.Commit();
		}

		// The trait changes behavior only, so it is neither recorded nor compared. The opened space has the trait it was asked for
		using (var space = OpenFlagged(folder, createdWithTheTrait ? plain : comparing)) {
			Assert.That(space.Traits.HasFlag(ObjectSpaceTraits.CompareAtFlush), Is.EqualTo(!createdWithTheTrait));
			Assert.That(space.Get<FlaggedOwner>(0).Name, Is.EqualTo("alpha"));
		}
	}

	[Test]
	public void WithoutTheTrait_AnObjectMadeWithNew_IsStillRefused() {
		// A garbage-collected space that goes by dirty flags stores pointers at tracked objects only
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = OpenFlagged(folder, ObjectSpaceTraits.AutoSave | ObjectSpaceTraits.GarbageCollect);
		var flagged = space.New<FlaggedOwner>();
		flagged.Name = "alpha";
		flagged.Other = new FlaggedOwner { Name = "made with new" };
		Assert.That(() => space.Flush(), Throws.InvalidOperationException.With.Message.Contains("not tracked"));
	}

	#region Helper Methods

	/// <summary>Declares the plain model, whose dimensions have no dirty flag, with owners as the root dimension.</summary>
	private static ObjectSpaceBuilder PlainBuilder(bool garbageCollection) {
		// A space without garbage collection stores a referenced target inside its owner, so it needs no root
		var builder = new ObjectSpaceBuilder();
		if (garbageCollection)
			builder.WithGarbageCollection();
		builder
			.AutoLoad()
			.AddDimension<PlainOwner>()
				.Done()
			.AddDimension<PlainTarget>()
				.Done();
		return builder;
	}

	/// <summary>Opens a file space over the plain model that saves at flush by comparison.</summary>
	private static FileObjectSpace Open(string folder, bool garbageCollection)
		=> (FileObjectSpace)PlainBuilder(garbageCollection)
			.AutoSave()
			.CompareAtFlush()
			.UseFile(Path.Combine(folder, "app.db"))
			.Build();

	/// <summary>Opens a file space over the flagged model with exactly the traits given.</summary>
	private static FileObjectSpace OpenFlagged(string folder, ObjectSpaceTraits traits) {
		// Each trait is applied through its builder verb, as a product would
		var builder = new ObjectSpaceBuilder();
		if (traits.HasFlag(ObjectSpaceTraits.MetaData))
			builder.StoreMetaData();
		if (traits.HasFlag(ObjectSpaceTraits.AutoSave))
			builder.AutoSave();
		if (traits.HasFlag(ObjectSpaceTraits.CompareAtFlush))
			builder.CompareAtFlush();
		if (traits.HasFlag(ObjectSpaceTraits.GarbageCollect))
			builder.WithGarbageCollection();
		builder
			.AutoLoad()
			.UseFile(Path.Combine(folder, "app.db"))
			.AddDimension<FlaggedOwner>()
				.WithChangeTrackingVia(x => x.Dirty)
				.Done();
		return (FileObjectSpace)builder.Build();
	}

	/// <summary>Makes the owner every test starts from, with two tags, three scores and a part. The commit that follows stores it.</summary>
	private static PlainOwner StoreOwner(ObjectSpace space) {
		// The space makes the owner, and everything inside it is made with plain new
		var owner = space.New<PlainOwner>();
		owner.Name = "alpha";
		owner.Number = 1;
		owner.Note = "note";
		owner.Tags = ["a", "b"];
		owner.Scores = [1, 2, 3];
		owner.Part = new PlainPart { Text = "part" };
		return owner;
	}

	/// <summary>
	/// Stores an owner in <paramref name="space"/>, deletes it and returns only a weak reference to it. It is a method of its own,
	/// never inlined, so that no local of the calling test keeps the owner alive when the test asks the collector whether it is free.
	/// </summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference StoreDeleteAndForget(FileObjectSpace space) {
		// The commit stores the owner and gives it a baseline, and the delete takes it out of the space
		var owner = StoreOwner(space);
		space.Commit();
		space.Delete(owner);
		space.Commit();
		return new WeakReference(owner);
	}

	/// <summary>Counts the objects written to any dimension of <paramref name="space"/> from now on. Reads are not counted.</summary>
	private static Func<int> CountWrites(ObjectSpace space) {
		// Every add and update of an object passes through its dimension's object stream
		var writes = 0;
		foreach (var dimension in space.Dimensions)
			dimension.Container.ObjectStream.PostItemOperation += (_, _, operation) => {
				if (operation != ObjectStreamOperationType.Read)
					writes++;
			};
		return () => writes;
	}

	#endregion

	#region Inner Types

	/// <summary>A root object without a dirty flag, with one member of each kind a change can hide in.</summary>
	[Root]
	public class PlainOwner {
		[Identity]
		public string Name { get; set; }

		public int Number { get; set; }

		/// <summary>A public field, which is stored as a property is.</summary>
		public string Note;

		public List<string> Tags { get; set; }

		public int[] Scores { get; set; }

		/// <summary>An object of a type that is no dimension, stored inside the owner.</summary>
		public PlainPart Part { get; set; }

		/// <summary>An object of another dimension, stored as a pointer when the space collects garbage.</summary>
		public PlainTarget Target { get; set; }
	}

	/// <summary>A component of an owner. Its type is no dimension.</summary>
	public class PlainPart {
		public string Text { get; set; }
	}

	/// <summary>A non-root object without a dirty flag, which lives for as long as something references it.</summary>
	public class PlainTarget {
		public string Key { get; set; }

		/// <summary>Another target, so that unknown objects can form a chain.</summary>
		public PlainTarget Next { get; set; }

		/// <summary>The owner a chain belongs to, which closes a cycle.</summary>
		public PlainOwner Owner { get; set; }
	}

	/// <summary>A root object whose dimension has a dirty flag that nothing sets automatically.</summary>
	[Root]
	public class FlaggedOwner {
		[Identity]
		public string Name { get; set; }

		/// <summary>Another object of the same dimension.</summary>
		public FlaggedOwner Other { get; set; }

		[Transient]
		public bool Dirty { get; set; }
	}

	#endregion
}
