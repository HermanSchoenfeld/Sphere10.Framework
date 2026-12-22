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
using static Sphere10.Framework.Tests.BSOBTestData;

namespace Sphere10.Framework.Tests;

/// <summary>Adds, replaces, removes, commits, rolls back, purges and reopens a <see cref="BSOBDictionary"/> over a temporary file with small file pages.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class BSOBDictionaryTests {

	/// <summary>Keeps committed values of different sizes over several pages, and reads them back once the file is opened again.</summary>
	[Test]
	public void CommittedValuesSurviveReopen([Values(1, 3, 100)] int pageSize) {
		// Commit keys with values of growing size, the first one empty
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var expected = Enumerable.Range(0, 50).ToDictionary(i => Key(i), i => Value(i, i), ByteArrayEqualityComparer.Instance);
		using (var dictionary = new BSOBDictionary(fileDescriptor, pageSize)) {
			foreach (var (key, value) in expected)
				dictionary.Add(key, value);
			dictionary.Commit();
		}

		// The reopened dictionary reads every value
		using (var dictionary = new BSOBDictionary(fileDescriptor, pageSize))
			AssertHolds(dictionary, expected);
	}

	/// <summary>
	/// Appends a record for each replacement and removal, so the latest record of a key wins, names the key's record index and orders the enumeration, also once
	/// the file is opened again.
	/// </summary>
	[Test]
	public void LatestRecordOfAKeyWins([Values(1, 4)] int pageSize) {
		// Replace one key twice, remove another, and remove a third before adding it back
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor, pageSize)) {
			dictionary.Add(Key(1), Value(1, 3));
			dictionary.Add(Key(2), Value(2, 3));
			dictionary.Add(Key(3), Value(3, 3));
			dictionary[Key(1)] = Value(10, 7);
			dictionary.Update(Key(1), Value(11, 1));
			Assert.That(dictionary.Remove(Key(2)), Is.True);
			Assert.That(dictionary.Remove(Key(2)), Is.False);
			dictionary.Add(Key(4), Value(4, 2));
			Assert.That(dictionary.Remove(new KeyValuePair<byte[], byte[]>(Key(4), Value(5, 2))), Is.False);
			Assert.That(dictionary.Remove(new KeyValuePair<byte[], byte[]>(Key(4), Value(4, 2))), Is.True);
			dictionary[Key(4)] = Value(40, 5);
			AssertLatestRecords(dictionary);
			dictionary.Commit();
		}

		// The reopened dictionary reads the same latest records
		using (var dictionary = new BSOBDictionary(fileDescriptor, pageSize))
			AssertLatestRecords(dictionary);

		// Records 0 to 8 are the three additions, two replacements, a removal, an addition, a removal and an addition
		static void AssertLatestRecords(BSOBDictionary dictionary) {
			var lookup = (ILookup<byte[], long>)dictionary;
			Assert.That(dictionary.Keys, Is.EqualTo(new[] { Key(3), Key(1), Key(4) }));
			Assert.That(dictionary.Values, Is.EqualTo(new[] { Value(3, 3), Value(11, 1), Value(40, 5) }));
			Assert.That(lookup[Key(1)], Is.EqualTo(new long[] { 4 }));
			Assert.That(lookup[Key(2)], Is.Empty);
			Assert.That(lookup[Key(3)], Is.EqualTo(new long[] { 2 }));
			Assert.That(lookup[Key(4)], Is.EqualTo(new long[] { 8 }));
			Assert.That(lookup.Contains(Key(2)), Is.False);
			Assert.That(lookup.Count, Is.EqualTo(3));
			Assert.That(dictionary.Contains(new KeyValuePair<byte[], byte[]>(Key(1), Value(11, 1))), Is.True);
			Assert.That(dictionary.Contains(new KeyValuePair<byte[], byte[]>(Key(1), Value(10, 7))), Is.False);
		}
	}

	/// <summary>
	/// Tells keys of the same checksum apart by their stored keys, through additions, replacements, removals and a reopen, using the key checksum it was given.
	/// </summary>
	[Test]
	public void KeysOfTheSameChecksumAreToldApart() {
		// Every key has the same checksum, so all keys share one group of the lookup
		var first = Key(1);
		var second = Key(2);
		var checksums = 0;
		var keyChecksum = new ActionChecksum<byte[]>(_ => {
			checksums++;
			return 7;
		});

		// Each key keeps its own value through a replacement and the removal of the other
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor, 2, keyChecksum)) {
			dictionary.Add(first, Value(1, 2));
			dictionary.Add(second, Value(2, 2));
			Assert.That(dictionary[first], Is.EqualTo(Value(1, 2)));
			Assert.That(dictionary[second], Is.EqualTo(Value(2, 2)));
			dictionary[second] = Value(3, 4);
			Assert.That(dictionary.Remove(first), Is.True);
			Assert.That(dictionary.ContainsKey(first), Is.False);
			Assert.That(dictionary[second], Is.EqualTo(Value(3, 4)));
			dictionary.Commit();
		}

		// The reopened dictionary holds the second key alone, and every lookup went through the given checksum
		using (var dictionary = new BSOBDictionary(fileDescriptor, 2, keyChecksum)) {
			Assert.That(dictionary.ContainsKey(first), Is.False);
			Assert.That(dictionary[second], Is.EqualTo(Value(3, 4)));
			Assert.That(dictionary.Count, Is.EqualTo(1));
		}
		Assert.That(checksums, Is.GreaterThan(0));
	}

	/// <summary>Refuses to add a key twice, to update or read a key it does not hold, and to store a null value, which would read back as a removal.</summary>
	[Test]
	public void InvalidChangesAreRefused() {
		// One key is stored
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using var dictionary = new BSOBDictionary(fileDescriptor);
		dictionary.Add(Key(1), Value(1, 1));

		// Each refused change leaves the dictionary as it was
		Assert.That(() => dictionary.Add(Key(1), Value(2, 1)), Throws.ArgumentException);
		Assert.That(() => dictionary.Update(Key(2), Value(2, 1)), Throws.TypeOf<KeyNotFoundException>());
		Assert.That(() => dictionary[Key(2)], Throws.TypeOf<KeyNotFoundException>());
		Assert.That(() => dictionary.Add(Key(3), null), Throws.ArgumentNullException);
		Assert.That(() => dictionary[Key(1)] = null, Throws.ArgumentNullException);
		Assert.That(dictionary.Count, Is.EqualTo(1));
		Assert.That(dictionary[Key(1)], Is.EqualTo(Value(1, 1)));
	}

	/// <summary>
	/// Rolls back records appended since the last commit, so the dictionary reads the committed values again before the rollback's handlers run, and keeps a change
	/// committed after the rollback.
	/// </summary>
	[Test]
	public void RollbackRestoresTheCommittedValues([Values(1, 3)] int pageSize) {
		// Commit three keys, then replace, remove and add without committing
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var committed = new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance) { [Key(1)] = Value(1, 2), [Key(2)] = Value(2, 3), [Key(3)] = Value(3, 4) };
		using (var dictionary = new BSOBDictionary(fileDescriptor, pageSize)) {
			foreach (var (key, value) in committed)
				dictionary.Add(key, value);
			dictionary.Commit();
			dictionary[Key(1)] = Value(9, 9);
			dictionary.Remove(Key(2));
			dictionary.Add(Key(4), Value(4, 1));
			var countSeenByHandler = -1L;
			dictionary.RolledBack += () => countSeenByHandler = dictionary.Count;
			dictionary.Rollback();

			// The dictionary holds the committed values, also for the handler, and a key added after the rollback is kept by a commit
			Assert.That(countSeenByHandler, Is.EqualTo(3));
			AssertHolds(dictionary, committed);
			dictionary.Add(Key(5), Value(5, 5));
			dictionary.Commit();
		}

		// The file holds the committed values and the key added after the rollback
		committed[Key(5)] = Value(5, 5);
		using (var dictionary = new BSOBDictionary(fileDescriptor, pageSize))
			AssertHolds(dictionary, committed);
	}

	/// <summary>Discards records appended since the last commit when the dictionary closes its file.</summary>
	[Test]
	public void DisposingWithoutCommitDiscardsTheChanges() {
		// Commit one key, then add another and remove the first without committing
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor)) {
			dictionary.Add(Key(1), Value(1, 1));
			dictionary.Commit();
			dictionary.Add(Key(2), Value(2, 2));
			dictionary.Remove(Key(1));
		}

		// The file holds the committed key alone
		using (var dictionary = new BSOBDictionary(fileDescriptor))
			AssertHolds(dictionary, new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance) { [Key(1)] = Value(1, 1) });
	}

	/// <summary>
	/// Purges the replaced records and the records that removed keys, which shrinks the file and leaves no sibling file, and keeps every value through new changes
	/// and a reopen.
	/// </summary>
	[Test]
	public void PurgeKeepsOnlyTheLatestRecordOfEachKey([Values(1, 5)] int pageSize) {
		// Add forty keys, replace every third and remove every fifth, which leaves stale records in the file
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var expected = new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance);
		using (var dictionary = new BSOBDictionary(fileDescriptor, pageSize)) {
			for (var i = 0; i < 40; i++)
				dictionary.Add(Key(i), expected[Key(i)] = Value(i, 8));
			for (var i = 0; i < 40; i += 3)
				dictionary[Key(i)] = expected[Key(i)] = Value(i + 100, 3);
			for (var i = 0; i < 40; i += 5) {
				dictionary.Remove(Key(i));
				expected.Remove(Key(i));
			}
			dictionary.Commit();
			var lengthBeforePurge = new FileInfo(fileDescriptor.Path).Length;
			dictionary.Purge();

			// The file is smaller, no sibling is left, and the latest records follow one another in the file
			Assert.That(new FileInfo(fileDescriptor.Path).Length, Is.LessThan(lengthBeforePurge));
			Assert.That(File.Exists(PurgeFilePath(fileDescriptor)), Is.False);
			Assert.That(File.Exists(PurgeDoneFilePath(fileDescriptor)), Is.False);
			var lookup = (ILookup<byte[], long>)dictionary;
			Assert.That(lookup.SelectMany(group => group), Is.EqualTo(Enumerable.Range(0, expected.Count).Select(i => (long)i)));
			AssertHolds(dictionary, expected);

			// The purged dictionary takes new changes
			dictionary.Add(Key(1000), expected[Key(1000)] = Value(1000, 2));
			dictionary.Commit();
		}

		// The reopened file holds the purged keys and the one added after the purge
		using (var dictionary = new BSOBDictionary(fileDescriptor, pageSize))
			AssertHolds(dictionary, expected);
	}

	/// <summary>Commits the changes made before a purge, which the purged file then holds.</summary>
	[Test]
	public void PurgeCommitsTheChangesBeforeIt() {
		// Add keys without committing, purge, and close without committing
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor)) {
			dictionary.Add(Key(1), Value(1, 1));
			dictionary.Add(Key(2), Value(2, 2));
			dictionary.Remove(Key(1));
			dictionary.Purge();
		}

		// The file holds what the dictionary held when it was purged
		using (var dictionary = new BSOBDictionary(fileDescriptor))
			AssertHolds(dictionary, new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance) { [Key(2)] = Value(2, 2) });
	}

	/// <summary>Deletes, on opening, a purge file that was never marked done, so the dictionary reads its own file.</summary>
	[Test]
	public void UnfinishedPurgeIsDiscardedOnOpen() {
		// Commit a key, then leave a purge file without its mark beside the file
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor)) {
			dictionary.Add(Key(1), Value(1, 1));
			dictionary.Commit();
		}
		File.WriteAllBytes(PurgeFilePath(fileDescriptor), [1, 2, 3]);

		// The purge file is gone, and the dictionary holds the committed key
		using (var dictionary = new BSOBDictionary(fileDescriptor))
			AssertHolds(dictionary, new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance) { [Key(1)] = Value(1, 1) });
		Assert.That(File.Exists(PurgeFilePath(fileDescriptor)), Is.False);
	}

	/// <summary>Moves, on opening, a purge file that was marked done over the dictionary's file, so the dictionary reads the purged records.</summary>
	[Test]
	public void PurgeMarkedDoneIsFinishedOnOpen() {
		// The dictionary holds two keys, and a purge file holding one of them was marked done before a crash
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using var purgedTempFile = CreateTempFile(out var purgedFileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor)) {
			dictionary.Add(Key(1), Value(1, 1));
			dictionary.Add(Key(2), Value(2, 2));
			dictionary.Commit();
		}
		using (var purged = new BSOBDictionary(purgedFileDescriptor)) {
			purged.Add(Key(2), Value(2, 2));
			purged.Commit();
		}
		File.Copy(purgedFileDescriptor.Path, PurgeFilePath(fileDescriptor));
		Tools.FileSystem.CreateBlankFile(PurgeDoneFilePath(fileDescriptor));

		// The dictionary reads the purged records, and neither the purge file nor its mark is left
		using (var dictionary = new BSOBDictionary(fileDescriptor))
			AssertHolds(dictionary, new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance) { [Key(2)] = Value(2, 2) });
		Assert.That(File.Exists(PurgeFilePath(fileDescriptor)), Is.False);
		Assert.That(File.Exists(PurgeDoneFilePath(fileDescriptor)), Is.False);
	}

	/// <summary>Deletes, on opening, a done mark whose purge file was already moved over the dictionary's file.</summary>
	[Test]
	public void DoneMarkWithoutPurgeFileIsDeletedOnOpen() {
		// Commit a key, then leave the mark alone beside the file
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor)) {
			dictionary.Add(Key(1), Value(1, 1));
			dictionary.Commit();
		}
		Tools.FileSystem.CreateBlankFile(PurgeDoneFilePath(fileDescriptor));

		// The mark is gone, and the dictionary holds the committed key
		using (var dictionary = new BSOBDictionary(fileDescriptor))
			AssertHolds(dictionary, new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance) { [Key(1)] = Value(1, 1) });
		Assert.That(File.Exists(PurgeDoneFilePath(fileDescriptor)), Is.False);
	}

	/// <summary>Refuses use until a dictionary opened without loading reads its records, raising the load events once.</summary>
	[Test]
	public void DictionaryOpenedWithoutLoadingRefusesUseUntilLoaded() {
		// Commit a key and open the file without loading it
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor)) {
			dictionary.Add(Key(1), Value(1, 1));
			dictionary.Commit();
		}
		using var unloaded = new BSOBDictionary(fileDescriptor, accessMode: FileAccessMode.OpenOrCreate);
		Assert.That(unloaded.RequiresLoad, Is.True);
		Assert.That(() => unloaded.ContainsKey(Key(1)), Throws.InvalidOperationException);

		// Loading reads the records once
		var loadedEvents = 0;
		unloaded.Loaded += _ => loadedEvents++;
		unloaded.Load();
		unloaded.Load();
		Assert.That(unloaded.RequiresLoad, Is.False);
		Assert.That(loadedEvents, Is.EqualTo(1));
		Assert.That(unloaded[Key(1)], Is.EqualTo(Value(1, 1)));
	}

	/// <summary>Reads a file opened for reading only and refuses every change to it.</summary>
	[Test]
	public void ReadOnlyDictionaryRefusesChanges() {
		// Commit a key and open the file for reading only
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor)) {
			dictionary.Add(Key(1), Value(1, 1));
			dictionary.Commit();
		}
		using var readOnly = new BSOBDictionary(fileDescriptor, accessMode: FileAccessMode.Read | FileAccessMode.AutoLoad);

		// The key reads back, and each change is refused
		Assert.That(readOnly.IsReadOnly, Is.True);
		Assert.That(readOnly[Key(1)], Is.EqualTo(Value(1, 1)));
		Assert.That(() => readOnly.Add(Key(2), Value(2, 2)), Throws.TypeOf<NotSupportedException>());
		Assert.That(() => readOnly.Remove(Key(1)), Throws.TypeOf<NotSupportedException>());
		Assert.That(() => readOnly.Clear(), Throws.TypeOf<NotSupportedException>());
		Assert.That(() => readOnly.Purge(), Throws.TypeOf<NotSupportedException>());
	}

	/// <summary>Removes every record with a clear, which a commit keeps and a reopen reads, and takes new keys after it.</summary>
	[Test]
	public void ClearRemovesEveryRecord() {
		// Commit two keys, clear them and add another
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor, 2)) {
			dictionary.Add(Key(1), Value(1, 1));
			dictionary.Add(Key(2), Value(2, 2));
			dictionary.Commit();
			dictionary.Clear();
			Assert.That(dictionary.Count, Is.Zero);
			dictionary.Add(Key(3), Value(3, 3));
			dictionary.Commit();
		}

		// The file holds the key added after the clear
		using (var dictionary = new BSOBDictionary(fileDescriptor, 2))
			AssertHolds(dictionary, new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance) { [Key(3)] = Value(3, 3) });
	}

	/// <summary>Fails an enumeration once the dictionary changes under it.</summary>
	[Test]
	public void EnumerationFailsOnceTheDictionaryChanges() {
		// Two keys are stored
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using var dictionary = new BSOBDictionary(fileDescriptor);
		dictionary.Add(Key(1), Value(1, 1));
		dictionary.Add(Key(2), Value(2, 1));

		// A key added after the first one is enumerated fails the next step
		Assert.That(() => {
			foreach (var _ in dictionary.Keys)
				dictionary.Add(Key(3), Value(3, 1));
		}, Throws.InvalidOperationException);
	}

	/// <summary>Holds what a dictionary in memory holds through random additions, replacements, removals, commits, rollbacks, purges and reopens.</summary>
	[Test]
	public void MatchesADictionaryThroughRandomChanges([Values(31337, 4242)] int seed) {
		// Few keys make replacements and removals common, and every step changes the dictionary, its file or both
		var random = new Random(seed);
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var committed = new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance);
		var current = new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance);
		var dictionary = new BSOBDictionary(fileDescriptor, 7);
		try {
			for (var step = 1; step <= 1500; step++) {
				var key = Key(random.Next(60));
				var action = random.Next(100);
				if (action < 50)
					dictionary[key] = current[key] = Value(random.Next(), random.Next(20));
				else if (action < 80)
					Assert.That(dictionary.Remove(key), Is.EqualTo(current.Remove(key)));
				else if (action < 90) {
					dictionary.Commit();
					committed = new Dictionary<byte[], byte[]>(current, ByteArrayEqualityComparer.Instance);
				} else if (action < 94) {
					dictionary.Rollback();
					current = new Dictionary<byte[], byte[]>(committed, ByteArrayEqualityComparer.Instance);
				} else if (action < 97) {
					dictionary.Purge();
					committed = new Dictionary<byte[], byte[]>(current, ByteArrayEqualityComparer.Instance);
				} else {
					dictionary.Dispose();
					dictionary = new BSOBDictionary(fileDescriptor, 7);
					current = new Dictionary<byte[], byte[]>(committed, ByteArrayEqualityComparer.Instance);
				}

				// The dictionary holds what the one in memory holds
				if (step % 250 == 0)
					AssertHolds(dictionary, current);
			}
		} finally {
			dictionary.Dispose();
		}
	}

	// Asserts that a dictionary holds exactly the expected keys and values, read by key and by enumeration
	private static void AssertHolds(BSOBDictionary dictionary, IDictionary<byte[], byte[]> expected) {
		// Each key reads its value, and the enumeration holds the same keys
		Assert.That(dictionary.Count, Is.EqualTo(expected.Count));
		foreach (var (key, value) in expected) {
			Assert.That(dictionary.TryGetValue(key, out var actual), Is.True);
			Assert.That(actual, Is.EqualTo(value));
		}
		Assert.That(dictionary.Keys.Select(Convert.ToHexString).Order(), Is.EqualTo(expected.Keys.Select(Convert.ToHexString).Order()));
	}
}
