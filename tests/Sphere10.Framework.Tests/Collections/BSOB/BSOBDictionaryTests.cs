// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using static Sphere10.Framework.Tests.BSOBTestData;

namespace Sphere10.Framework.Tests;

/// <summary>Adds, replaces, removes, commits, rolls back, purges and reopens a <see cref="BSOBDictionary"/> over a temporary file with small file pages.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class BSOBDictionaryTests {
	private const string ChildDirectoryVariable = "SPHERE10_BSOB_CHILD_DIRECTORY";
	private const string ChildReadyFileName = "child.ready";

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

			// The file is smaller, no sibling, header or uncommitted page is left, and the latest records follow one another in the file
			Assert.That(new FileInfo(fileDescriptor.Path).Length, Is.LessThan(lengthBeforePurge));
			Assert.That(File.Exists(PurgeFilePath(fileDescriptor)), Is.False);
			Assert.That(File.Exists(PurgeTransactionFilePath(fileDescriptor)), Is.False);
			Assert.That(Directory.GetFiles(fileDescriptor.PagesDirectoryPath), Is.Empty);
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

	/// <summary>Deletes, on opening, a purge file whose transaction never began, so the dictionary reads its own file.</summary>
	[Test]
	public void UnfinishedPurgeIsDiscardedOnOpen() {
		// Commit a key, then leave a purge file without a transaction beside the file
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

	/// <summary>
	/// Finishes, on opening, a purge whose file transaction a crash interrupted while committing, so the dictionary reads the purged records and nothing of the purge
	/// is left.
	/// </summary>
	[Test]
	public void PurgeInterruptedWhileCommittingIsFinishedOnOpen() {
		// The dictionary holds two keys, and a crash interrupted the commit of a purge that keeps one of them
		using var tempFile = CreateTempFile(out var fileDescriptor);
		CommitTwoKeys(fileDescriptor);
		var purgedBytes = PurgedBytes(Key(2), Value(2, 2));
		LeaveInterruptedPurge(fileDescriptor, purgedBytes, FileTransactionState.Committing);

		// The dictionary reads the purged records, which the file holds committed
		using (var dictionary = new BSOBDictionary(fileDescriptor))
			AssertHolds(dictionary, new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance) { [Key(2)] = Value(2, 2) });
		Assert.That(File.ReadAllBytes(fileDescriptor.Path), Is.EqualTo(purgedBytes));
		AssertNoPurgeLeft(fileDescriptor);
	}

	/// <summary>
	/// Rolls back, on opening, a purge whose file transaction a crash interrupted before it committed, so the dictionary reads its own records and nothing of the
	/// purge is left.
	/// </summary>
	[Test]
	public void PurgeInterruptedBeforeCommittingIsRolledBackOnOpen() {
		// The dictionary holds two keys, and a crash interrupted a purge that had written its records into the file without committing them
		using var tempFile = CreateTempFile(out var fileDescriptor);
		CommitTwoKeys(fileDescriptor);
		var committedBytes = File.ReadAllBytes(fileDescriptor.Path);
		LeaveInterruptedPurge(fileDescriptor, PurgedBytes(Key(2), Value(2, 2)), FileTransactionState.HasChanges);

		// The dictionary reads both keys from the file as it was committed
		using (var dictionary = new BSOBDictionary(fileDescriptor))
			AssertHolds(dictionary, TwoKeys());
		Assert.That(File.ReadAllBytes(fileDescriptor.Path), Is.EqualTo(committedBytes));
		AssertNoPurgeLeft(fileDescriptor);
	}

	/// <summary>
	/// Rolls back, on opening, the uncommitted pages that a purge left in the file without the header of its transaction, while the purge file remains, so the
	/// dictionary reads its own records.
	/// </summary>
	[Test]
	public void UncommittedPagesOfAPurgeWithoutHeaderAreRolledBackOnOpen() {
		// The dictionary holds two keys, and a crash left the uncommitted pages of a purge but not its header
		using var tempFile = CreateTempFile(out var fileDescriptor);
		CommitTwoKeys(fileDescriptor);
		var committedBytes = File.ReadAllBytes(fileDescriptor.Path);
		LeaveInterruptedPurge(fileDescriptor, PurgedBytes(Key(2), Value(2, 2)), null);

		// The dictionary reads both keys from the file as it was committed
		using (var dictionary = new BSOBDictionary(fileDescriptor))
			AssertHolds(dictionary, TwoKeys());
		Assert.That(File.ReadAllBytes(fileDescriptor.Path), Is.EqualTo(committedBytes));
		AssertNoPurgeLeft(fileDescriptor);
	}

	/// <summary>
	/// Keeps its file through purges while another thread keeps trying to open it, as a virus scanner might, so the purges commit and a later commit survives a
	/// reopen.
	/// </summary>
	[Test]
	public void PurgeKeepsTheFileWhileAnotherHandleTriesToTakeIt() {
		// The dictionary holds replaced records for the purges to drop
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var expected = new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance);
		using (var dictionary = new BSOBDictionary(fileDescriptor, 3)) {
			for (var i = 0; i < 30; i++)
				dictionary[Key(i % 10)] = expected[Key(i % 10)] = Value(i, 12);
			dictionary.Commit();

			// Another thread tries to open the file throughout the purges, and holds it for a moment whenever it succeeds
			var timesTaken = 0;
			using var stop = new CancellationTokenSource();
			var contender = Task.Run(() => {
				while (!stop.IsCancellationRequested) {
					try {
						using (new FileStream(fileDescriptor.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
							Interlocked.Increment(ref timesTaken);
							Thread.Sleep(5);
						}
					} catch (IOException) {
					}
				}
			});
			try {
				for (var purge = 0; purge < 10; purge++)
					dictionary.Purge();
			} finally {
				stop.Cancel();
				contender.Wait();
			}

			// The file was never let go, and the purged dictionary takes a commit
			Assert.That(timesTaken, Is.Zero);
			dictionary.Add(Key(100), expected[Key(100)] = Value(100, 3));
			dictionary.Commit();
		}

		// The reopened file holds the purged keys and the key committed after the purges
		using (var dictionary = new BSOBDictionary(fileDescriptor, 3))
			AssertHolds(dictionary, expected);
		AssertNoPurgeLeft(fileDescriptor);
	}

	/// <summary>
	/// Reads only the committed records after a child process was killed while it wrote uncommitted records over many pages, discarding the pages it left beside
	/// the file.
	/// </summary>
	[Test]
	public void KilledWriterLeavesOnlyTheCommittedRecords() {
		// The child commits two keys, then writes uncommitted records until it is killed, which leaves their pages beside the file
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var directory = Path.GetDirectoryName(fileDescriptor.Path);
		using (var child = StartChildTest(nameof(WriteUncommittedRecordsUntilKilled), directory, out var output)) {
			try {
				WaitForChildFile(Path.Combine(directory, ChildReadyFileName), child, output);
				Assert.That(Directory.GetFiles(fileDescriptor.PagesDirectoryPath), Is.Not.Empty);
			} finally {
				child.Kill(true);
				child.WaitForExit();
			}
		}

		// The reopened file holds the committed keys, and no uncommitted page is left
		using (var dictionary = new BSOBDictionary(fileDescriptor))
			AssertHolds(dictionary, TwoKeys());
		Assert.That(Directory.GetFiles(fileDescriptor.PagesDirectoryPath), Is.Empty);
	}

	/// <summary>
	/// Commits two keys, then adds keys without committing until the process is killed. <see cref="KilledWriterLeavesOnlyTheCommittedRecords"/> runs it in a child
	/// process, which it kills.
	/// </summary>
	[Test]
	[Explicit("Runs in the child process that KilledWriterLeavesOnlyTheCommittedRecords starts and kills")]
	public void WriteUncommittedRecordsUntilKilled() {
		// The parent names the folder of the file
		var directory = Environment.GetEnvironmentVariable(ChildDirectoryVariable);
		Assume.That(directory, Is.Not.Null.And.Not.Empty);
		var dictionary = new BSOBDictionary(FileDescriptorIn(directory));
		foreach (var (key, value) in TwoKeys())
			dictionary.Add(key, value);
		dictionary.Commit();

		// Enough uncommitted keys spill their pages beside the file before the parent is told, and more keys follow until the process dies
		for (var i = 0; i < 200; i++)
			dictionary.Add(Key(1000 + i), Value(i, 16));
		File.WriteAllText(Path.Combine(directory, ChildReadyFileName), string.Empty);
		for (var i = 200; ; i++)
			dictionary[Key(1000 + i % 5000)] = Value(i, 16);
	}

	/// <summary>
	/// Rolls back, on opening for writing, the uncommitted pages that a crash left beside the file, whose bytes are no records, so the dictionary reads only its
	/// committed records.
	/// </summary>
	[Test]
	public void UncommittedPagesACrashLeftAreRolledBackOnOpen() {
		// The dictionary holds two keys, and a crash left bytes that are no records in uncommitted pages after them
		using var tempFile = CreateTempFile(out var fileDescriptor);
		CommitTwoKeys(fileDescriptor);
		var committedBytes = File.ReadAllBytes(fileDescriptor.Path);
		LeaveUncommittedPages(fileDescriptor, Value(7, 500));

		// The dictionary reads both keys from the file as it was committed, and no page is left
		using (var dictionary = new BSOBDictionary(fileDescriptor))
			AssertHolds(dictionary, TwoKeys());
		Assert.That(File.ReadAllBytes(fileDescriptor.Path), Is.EqualTo(committedBytes));
		Assert.That(Directory.GetFiles(fileDescriptor.PagesDirectoryPath), Is.Empty);
	}

	/// <summary>Refuses to open for reading a file beside which a crash left uncommitted pages, which a dictionary opened for writing then discards.</summary>
	[Test]
	public void ReadOnlyOpenRefusesUncommittedPagesACrashLeft() {
		// The dictionary holds two keys, and a crash left uncommitted pages after them
		using var tempFile = CreateTempFile(out var fileDescriptor);
		CommitTwoKeys(fileDescriptor);
		LeaveUncommittedPages(fileDescriptor, Value(7, 500));

		// The reader is refused and leaves the pages, which a writer discards, and a reader then reads the committed keys
		Assert.That(() => new BSOBDictionary(fileDescriptor, accessMode: FileAccessMode.Read | FileAccessMode.AutoLoad), Throws.InvalidOperationException);
		Assert.That(Directory.GetFiles(fileDescriptor.PagesDirectoryPath), Is.Not.Empty);
		new BSOBDictionary(fileDescriptor).Dispose();
		using (var dictionary = new BSOBDictionary(fileDescriptor, accessMode: FileAccessMode.Read | FileAccessMode.AutoLoad))
			AssertHolds(dictionary, TwoKeys());
	}

	/// <summary>Releases its file when opening fails, so the file opens again at once.</summary>
	[Test]
	public void FailedOpenReleasesTheFile() {
		// The file holds bytes that are no list of records
		using var tempFile = CreateTempFile(out var fileDescriptor);
		File.WriteAllBytes(fileDescriptor.Path, Tools.Array.Gen(300, (byte)0xFF));

		// Each dictionary fails to open, and nothing holds the file afterwards
		Assert.That(() => new BSOBDictionary(fileDescriptor), Throws.InstanceOf<InvalidDataFormatException>());
		Assert.That(() => new BSOBDictionary<long>(fileDescriptor), Throws.InstanceOf<InvalidDataFormatException>());
		Assert.That(() => new BSOBHashSet(fileDescriptor), Throws.InstanceOf<InvalidDataFormatException>());
		using (File.Open(fileDescriptor.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
		}
	}

	/// <summary>Loads, commits and rolls back through the asynchronous members, each of which runs its synchronous member on the thread pool.</summary>
	[Test]
	public async Task AsynchronousMembersLoadCommitAndRollBack() {
		// A dictionary opened without loading is loaded, committed and rolled back asynchronously
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using var dictionary = new BSOBDictionary(fileDescriptor, accessMode: FileAccessMode.OpenOrCreate);
		await dictionary.LoadAsync();
		dictionary.Add(Key(1), Value(1, 1));
		await dictionary.CommitAsync();
		dictionary.Add(Key(2), Value(2, 2));
		await dictionary.RollbackAsync();

		// The committed key alone is left
		AssertHolds(dictionary, new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance) { [Key(1)] = Value(1, 1) });
	}

	/// <summary>
	/// Hashes keys by default under a random key of each dictionary's own, so the hashes of the same keys differ between dictionaries and nobody can choose keys
	/// that share a hash.
	/// </summary>
	[Test]
	public void DefaultKeyChecksumIsKeyedPerDictionary() {
		// Two dictionaries hash the same keys
		using var firstFile = CreateTempFile(out var firstDescriptor);
		using var secondFile = CreateTempFile(out var secondDescriptor);
		using var first = new BSOBDictionary(firstDescriptor);
		using var second = new BSOBDictionary(secondDescriptor);
		var keys = Enumerable.Range(0, 16).Select(i => Key(i)).ToArray();
		var firstChecksums = keys.Select(key => KeyChecksum(first).CalculateChecksum(key)).ToArray();

		// Each dictionary hashes a key the same way every time, and the two dictionaries hash the keys differently
		Assert.That(keys.Select(key => KeyChecksum(first).CalculateChecksum(key)), Is.EqualTo(firstChecksums));
		Assert.That(keys.Select(key => KeyChecksum(second).CalculateChecksum(key)), Is.Not.EqualTo(firstChecksums));
	}

	/// <summary>Keeps committed values through a reopen whatever byte order the file's descriptor stores numbers in.</summary>
	[Test]
	public void CommittedValuesSurviveReopenInEitherByteOrder([Values] Endianness endianness) {
		// Commit two keys under the descriptor's byte order
		using var tempFile = CreateTempFile(out var littleEndianDescriptor);
		var fileDescriptor = littleEndianDescriptor with { Endianness = endianness };
		CommitTwoKeys(fileDescriptor);

		// The reopened file holds both keys
		using var dictionary = new BSOBDictionary(fileDescriptor);
		AssertHolds(dictionary, TwoKeys());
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

	// The keys and values that CommitTwoKeys stores
	private static Dictionary<byte[], byte[]> TwoKeys()
		=> new(ByteArrayEqualityComparer.Instance) { [Key(1)] = Value(1, 1), [Key(2)] = Value(2, 2) };

	// Commits two keys to the dictionary stored in a file
	private static void CommitTwoKeys(Sphere10FrameworkFileDescriptor fileDescriptor) {
		// The dictionary closes its file once the keys are committed
		using var dictionary = new BSOBDictionary(fileDescriptor);
		foreach (var (key, value) in TwoKeys())
			dictionary.Add(key, value);
		dictionary.Commit();
	}

	// The bytes of a file whose dictionary holds one key, which a purge keeping only that key writes
	private static byte[] PurgedBytes(byte[] key, byte[] value) {
		// The dictionary is committed in a file of its own, which is read once closed
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary(fileDescriptor)) {
			dictionary.Add(key, value);
			dictionary.Commit();
		}
		return File.ReadAllBytes(fileDescriptor.Path);
	}

	// Leaves a purge as a crash would: the purge file beside the dictionary's file, its bytes written into the file by a transaction that did not commit, and the
	// transaction's header in the given state, or no header when the state is null
	private static void LeaveInterruptedPurge(Sphere10FrameworkFileDescriptor fileDescriptor, byte[] purgedBytes, FileTransactionState? headerState) {
		// The uncommitted pages and the header are saved while they wait, since closing the transaction rolls them back
		var savedDirectory = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var savedFiles = Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(savedDirectory)));
		var savedPagesDirectory = Path.Combine(savedDirectory, "pages");
		var savedHeader = Path.Combine(savedDirectory, "purge.txn");
		using (var transaction = new FileTransaction(PurgeTransactionFilePath(fileDescriptor), fileDescriptor.PagesDirectoryPath)) {
			var file = transaction.EnlistFile(fileDescriptor.Path, fileDescriptor.PageSize, fileDescriptor.MaxMemory);
			using (var fileStream = new ExtendedMemoryStream(file)) {
				fileStream.Write(purgedBytes);
				fileStream.SetLength(purgedBytes.Length);
			}
			transaction.Flush();
			if (headerState is { } state) {
				Tools.Reflection.SetPropertyValue(transaction, "Status", state);
				Tools.Reflection.InvokeMethod(transaction, "SaveHeader");
				File.Copy(PurgeTransactionFilePath(fileDescriptor), savedHeader);
			}
			Tools.FileSystem.CopyDirectory(fileDescriptor.PagesDirectoryPath, savedPagesDirectory);
			Tools.Reflection.SetPropertyValue(transaction, "Status", FileTransactionState.HasChanges);
			transaction.Rollback();
		}

		// The saved files come back as the crash left them, beside the purge file
		Tools.FileSystem.CopyDirectory(savedPagesDirectory, fileDescriptor.PagesDirectoryPath);
		if (headerState is not null)
			File.Copy(savedHeader, PurgeTransactionFilePath(fileDescriptor));
		File.WriteAllBytes(PurgeFilePath(fileDescriptor), purgedBytes);
	}

	// The checksum that picks a key's group in the lookup of a dictionary
	private static IItemChecksummer<byte[]> KeyChecksum(BSOBDictionary dictionary)
		=> (IItemChecksummer<byte[]>)typeof(BSOBDictionaryBase<byte[], long>)
			.GetField("_keyChecksum", BindingFlags.NonPublic | BindingFlags.Instance)
			.GetValue(dictionary);

	// Starts a test of this fixture in a child process, which runs the built test assembly and finds the file's folder in an environment variable. The child's
	// output is collected for a failure to report
	private static Process StartChildTest(string testName, string directory, out SynchronizedList<string> output) {
		// The child writes its test results into the file's folder, which goes with the test
		var startInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet") {
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			WorkingDirectory = directory
		};
		startInfo.ArgumentList.Add("test");
		startInfo.ArgumentList.Add(typeof(BSOBDictionaryTests).Assembly.Location);
		startInfo.ArgumentList.Add("--filter");
		startInfo.ArgumentList.Add($"FullyQualifiedName={typeof(BSOBDictionaryTests).FullName}.{testName}");
		startInfo.Environment[ChildDirectoryVariable] = directory;
		var lines = new SynchronizedList<string>();
		var child = Process.Start(startInfo);
		child.OutputDataReceived += (_, line) => lines.Add(line.Data);
		child.ErrorDataReceived += (_, line) => lines.Add(line.Data);
		child.BeginOutputReadLine();
		child.BeginErrorReadLine();
		output = lines;
		return child;
	}

	// Waits for a file that a child process writes, failing with the child's output when the child exits first or three minutes pass
	private static void WaitForChildFile(string path, Process child, SynchronizedList<string> output) {
		// Starting the test host takes seconds, so the file is looked for every tenth of a second
		var stopwatch = Stopwatch.StartNew();
		while (!File.Exists(path)) {
			if (child.HasExited || stopwatch.Elapsed > TimeSpan.FromMinutes(3))
				Assert.Fail(
					$"The child process {(child.HasExited ? "exited" : "timed out")} before writing {path}:{Environment.NewLine}"
					+ string.Join(Environment.NewLine, output.ToArray())
				);
			Thread.Sleep(100);
		}
	}

	// Asserts that neither the purge file, the header of its transaction nor an uncommitted page of the file is left
	private static void AssertNoPurgeLeft(Sphere10FrameworkFileDescriptor fileDescriptor) {
		// Opening the dictionary finished or undid the purge
		Assert.That(File.Exists(PurgeFilePath(fileDescriptor)), Is.False);
		Assert.That(File.Exists(PurgeTransactionFilePath(fileDescriptor)), Is.False);
		Assert.That(Directory.GetFiles(fileDescriptor.PagesDirectoryPath), Is.Empty);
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
