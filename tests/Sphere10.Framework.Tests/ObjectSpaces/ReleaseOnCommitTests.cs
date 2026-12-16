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
/// Tests for the <see cref="ObjectSpaceTraits.ReleaseOnCommit"/> trait, under which a commit of a file space lets go of every object
/// the space tracks. Each test compares a space that has the trait with one that does not, or reads its result from the file.
/// </summary>
[TestFixture]
[Category("StorageIntegration")]
[Parallelizable(ParallelScope.Children)]
public class ReleaseOnCommitTests {

	[Test]
	public void Commit_LetsGoOfATrackedObject_OnlyWithTheTrait([Values] bool releaseOnCommit) {
		// A stored record, whose instance the space tracks until the commit
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = Open(folder, releaseOnCommit, true);
		var record = space.New<Record>();
		record.Name = "alpha";
		Assert.That(space.Get<Record>(0), Is.SameAs(record));
		space.Commit();

		// A space with the trait reads the record again, and one without it hands out the instance it kept
		var after = space.Get<Record>(0);
		Assert.That(ReferenceEquals(after, record), Is.EqualTo(!releaseOnCommit));
		Assert.That(after.Name, Is.EqualTo("alpha"));
	}

	[Test]
	public void Commit_LeavesNoReferenceToAnObject_OnlyWithTheTrait([Values] bool releaseOnCommit) {
		// A stored record that only the space can still reach
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = Open(folder, releaseOnCommit, true);
		var record = StoreAndForget(space);
		space.Commit();

		// The collector frees it once the space has let go
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		Assert.That(record.IsAlive, Is.EqualTo(!releaseOnCommit));
	}

	[Test]
	public void ChangeToAnObjectLoadedAfterACommit_IsStoredByTheNextCommit() {
		// A stored record, released by the commit that stored it
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, true, true)) {
			space.New<Record>().Name = "alpha";
			space.Commit();

			// The instance read afterwards is tracked like any other, so a change inside its list is found
			space.Get<Record>(0).Items.Add("added after the release");
			space.Commit();
		}

		// The file holds the change
		using (var space = Open(folder, true, true))
			Assert.That(space.Get<Record>(0).Items, Is.EqualTo(new[] { "added after the release" }));
	}

	[Test]
	public void ChangeToAnInstanceFromBeforeTheCommit_IsNotStored() {
		// A stored record, whose instance the test keeps across the commit that releases it
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, true, true)) {
			var record = space.New<Record>();
			record.Name = "alpha";
			space.Commit();

			// The space no longer knows that instance, so no flush looks at it
			record.Items.Add("added to a released instance");
			space.Commit();
		}

		// The file holds the record as the first commit stored it
		using (var space = Open(folder, true, true)) {
			Assert.That(space.Count<Record>(), Is.EqualTo(1));
			Assert.That(space.Get<Record>(0).Items, Is.Empty);
		}
	}

	[Test]
	public void Commit_ForgetsAnObjectThatWasNeverSaved_OnlyWithTheTrait([Values] bool releaseOnCommit) {
		// A space that saves by hand, with a new record that nothing saved
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = Open(folder, releaseOnCommit, false);
		space.New<Record>().Name = "never saved";
		Assert.That(space.Count<Record>(), Is.EqualTo(1));
		space.Commit();

		// The count includes new objects the space still tracks, which a release has dropped
		Assert.That(space.Count<Record>(), Is.EqualTo(releaseOnCommit ? 0 : 1));
	}

	[Test]
	public void Rollback_StillDiscardsUncommittedObjects() {
		// One record is committed and released, and a second is made and rolled back
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var space = Open(folder, true, true);
		space.New<Record>().Name = "committed";
		space.Commit();
		space.New<Record>().Name = "rolled back";
		space.Rollback();

		// Only the committed record is left, and it reads back
		Assert.That(space.GetAll<Record>().Select(record => record.Name), Is.EqualTo(new[] { "committed" }));
	}

	[Test]
	public void StorageWithMetaData_OpensWithAndWithoutTheTrait([Values] bool createdWithTheTrait) {
		// The header of a space with metadata records its traits, and a space opened over it must match them
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using (var space = Open(folder, createdWithTheTrait, true, true)) {
			space.New<Record>().Name = "alpha";
			space.Commit();
		}

		// The trait changes behavior only, so it is neither recorded nor compared. The opened space has the trait it was asked for
		using (var space = Open(folder, !createdWithTheTrait, true, true)) {
			Assert.That(space.Traits.HasFlag(ObjectSpaceTraits.ReleaseOnCommit), Is.EqualTo(!createdWithTheTrait));
			Assert.That(space.Get<Record>(0).Name, Is.EqualTo("alpha"));
		}
	}

	#region Helper Methods

	/// <summary>
	/// Opens a file space over records, which have no dirty flag. With <paramref name="autoSave"/> a flush saves by comparison,
	/// and without it nothing is saved unless a test saves it.
	/// </summary>
	private static FileObjectSpace Open(string folder, bool releaseOnCommit, bool autoSave, bool metaData = false) {
		// Each trait is applied through its builder verb, as a product would
		var builder = new ObjectSpaceBuilder();
		if (metaData)
			builder.StoreMetaData();
		if (releaseOnCommit)
			builder.ReleaseOnCommit();
		if (autoSave)
			builder
				.AutoSave()
				.CompareAtFlush();
		builder
			.AutoLoad()
			.UseFile(Path.Combine(folder, "app.db"))
			.AddDimension<Record>()
				.Done();
		return (FileObjectSpace)builder.Build();
	}

	/// <summary>
	/// Makes a record in <paramref name="space"/> and returns only a weak reference to it. It is a method of its own, never inlined,
	/// so that no local of the calling test keeps the record alive when the test asks the collector whether it is free.
	/// </summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference StoreAndForget(ObjectSpace space) {
		// The strong reference ends with this method
		var record = space.New<Record>();
		record.Name = "alpha";
		return new WeakReference(record);
	}

	#endregion

	#region Inner Types

	/// <summary>A root object without a dirty flag, with a list for a change that no assignment makes.</summary>
	[Root]
	public class Record {
		[Identity]
		public string Name { get; set; }

		public List<string> Items { get; set; } = [];
	}

	#endregion
}
