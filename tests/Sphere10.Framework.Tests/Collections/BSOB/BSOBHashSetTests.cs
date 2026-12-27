// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using static Sphere10.Framework.Tests.BSOBTestData;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Adds, removes, looks up, commits, rolls back, purges and reopens a <see cref="BSOBHashSet"/> over a temporary file with small file pages, and runs the shared set
/// tests over it through a <see cref="ProjectedSet{T, TProjection}"/> of serialized items.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class BSOBHashSetTests : SetTestsBase {

	/// <summary>Adds each item once, removes an item, and reads the committed items back once the file is opened again.</summary>
	[Test]
	public void CommittedItemsSurviveReopen() {
		// Add three items, one of them twice, and remove one
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var set = new BSOBHashSet(fileDescriptor, 3)) {
			Assert.That(set.Add(Key(1)), Is.True);
			Assert.That(set.Add(Key(2)), Is.True);
			Assert.That(set.Add(Key(1)), Is.False);
			Assert.That(set.Add(Key(3)), Is.True);
			Assert.That(set.Remove(Key(2)), Is.True);
			Assert.That(set.Remove(Key(2)), Is.False);
			set.Commit();
		}

		// The reopened set holds the remaining items
		using (var set = new BSOBHashSet(fileDescriptor, 3)) {
			Assert.That(set.ToArray<byte[]>(), Is.EquivalentTo(new[] { Key(1), Key(3) }));
			Assert.That(set.Contains(Key(2)), Is.False);
			Assert.That(set.Count, Is.EqualTo(2));
		}
	}

	/// <summary>Rolls back items added and removed since the last commit, and purges the records of a removed item, keeping the rest through a reopen.</summary>
	[Test]
	public void RollbackAndPurgeKeepTheCommittedItems() {
		// Commit three items, then change them and roll back
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var set = new BSOBHashSet(fileDescriptor)) {
			set.UnionWith(new[] { Key(1), Key(2), Key(3) });
			set.Commit();
			set.Remove(Key(1));
			set.Add(Key(4));
			set.Rollback();
			Assert.That(set.ToArray<byte[]>(), Is.EquivalentTo(new[] { Key(1), Key(2), Key(3) }));

			// A removal is purged, which commits it
			set.Remove(Key(2));
			set.Purge();
		}

		// The reopened set holds the items left after the purge
		using (var set = new BSOBHashSet(fileDescriptor))
			Assert.That(set.ToArray<byte[]>(), Is.EquivalentTo(new[] { Key(1), Key(3) }));
	}

	/// <summary>
	/// Looks up the index of each item's latest record and enumerates the items with those indexes in record order, before and after a purge through
	/// <see cref="IBSOBCollection"/>, which numbers the kept records from zero.
	/// </summary>
	[Test]
	public void LookupNamesTheLatestRecordOfEachItem() {
		// Records 0 to 4 add three items, remove the second and add it again
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using var set = new BSOBHashSet(fileDescriptor, 2);
		set.Add(Key(1));
		set.Add(Key(2));
		set.Add(Key(3));
		set.Remove(Key(2));
		set.Add(Key(2));
		IBSOBCollection collection = set;
		Assert.That(collection[Key(1)], Is.EqualTo(new long[] { 0 }));
		Assert.That(collection[Key(2)], Is.EqualTo(new long[] { 4 }));
		Assert.That(collection[Key(4)], Is.Empty);
		Assert.That(collection.Contains(Key(3)), Is.True);
		Assert.That(collection.Count, Is.EqualTo(3));
		Assert.That(collection.Select(group => (group.Key, group.Single())), Is.EqualTo(new[] { (Key(1), 0L), (Key(3), 2L), (Key(2), 4L) }));

		// The purge keeps the latest records in their order, numbered from zero
		collection.Purge();
		Assert.That(collection.Select(group => (group.Key, group.Single())), Is.EqualTo(new[] { (Key(1), 0L), (Key(3), 1L), (Key(2), 2L) }));
	}

	/// <summary>Loads, commits and rolls back through the asynchronous members, each of which runs its synchronous member on the thread pool.</summary>
	[Test]
	public async Task AsynchronousMembersLoadCommitAndRollBack() {
		// A set opened without loading is loaded, committed and rolled back asynchronously
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using var set = new BSOBHashSet(fileDescriptor, accessMode: FileAccessMode.OpenOrCreate);
		await set.LoadAsync();
		set.Add(Key(1));
		await set.CommitAsync();
		set.Add(Key(2));
		await set.RollbackAsync();

		// The committed item alone is left
		Assert.That(set.ToArray<byte[]>(), Is.EqualTo(new[] { Key(1) }));
	}

	/// <summary>
	/// Opens a set over a temporary file that presents its items through their default serializer, so the shared set tests of strings and integers run over the
	/// stored bytes. Projected items are compared with <paramref name="comparer"/>, or their default comparer when it is null.
	/// </summary>
	protected override IDisposable CreateSet<TValue>(IEqualityComparer<TValue> comparer, out ISet<TValue> set) {
		// Equal items serialize to equal bytes, so the stored set decides membership
		var tempFile = CreateTempFile(out var fileDescriptor);
		var serializer = ItemSerializer<TValue>.Default;
		var storedSet = new BSOBHashSet(fileDescriptor);
		set = new ProjectedSet<byte[], TValue>(
			storedSet,
			bytes => serializer.DeserializeBytes(bytes, fileDescriptor.Endianness),
			item => serializer.SerializeToBytes(item, fileDescriptor.Endianness),
			comparer
		);
		return new Disposables(storedSet, tempFile);
	}
}
