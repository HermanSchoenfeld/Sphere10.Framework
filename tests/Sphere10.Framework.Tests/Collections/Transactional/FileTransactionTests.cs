// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using System.IO;
namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class FileTransactionTests {

	[Test]
	public void EnlistedFilesKeepTheirPageReapPolicyInTheTransactionHeader() {
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			var filePath = Path.Combine(fileBaseDir, "file.dat");
			File.WriteAllBytes(filePath, new byte[] { 1, 2, 3 });
			using var transaction = new FileTransaction(Path.Combine(txnBaseDir, "Test.txn"));
			var file = transaction.EnlistFile(filePath, 100, 1 * 100, CacheReapPolicy.LeastUsed);
			Assert.That(file.PageReapPolicy, Is.EqualTo(CacheReapPolicy.LeastUsed));
			Assert.That(file.FileDescriptor.PageReapPolicy, Is.EqualTo(CacheReapPolicy.LeastUsed));

			// Recovery re-enlists each file from the header it reads, so the header must carry the policy.
			var header = Tools.Object.SerializeToByteArray(FileTransaction.FileTransactionSerializableSurrogate.Dehydrate(transaction));
			var recovered = (FileTransaction.FileTransactionSerializableSurrogate)Tools.Object.DeserializeFromByteArray(header);
			Assert.That(recovered.EnlistedFiles.Single().PageReapPolicy, Is.EqualTo(CacheReapPolicy.LeastUsed));
		}
	}

	[Test]
	public void Sequential_CommitCommit() {
		var RNG = new Random(1231);
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");

		var original = RNG.NextBytes(111);

		var filePath = Path.Combine(fileBaseDir, "file.dat");
		File.WriteAllBytes(filePath, original);

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			var chunk1 = new byte[] { 1, 2, 3 };
			var chunk2 = new byte[] { 4, 5, 6 };
			using (var transaction = new FileTransaction(txnFile)) {
				var file = transaction.EnlistFile(filePath, 100, 1 * 100);

				file.AddRange(chunk1);
				transaction.Commit();
				// check no transaction files
				Assert.That(Tools.FileSystem.GetFiles(txnBaseDir).Count(), Is.EqualTo(0));
				file.AddRange(chunk2);
				transaction.Commit();
			}
			Assert.That(File.ReadAllBytes(filePath), Is.EqualTo(original.Concat(chunk1).Concat(chunk2)));
		}
	}

	[Test]
	public void Sequential_CommitRollback() {
		var RNG = new Random(1231);
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");

		var original = RNG.NextBytes(111);

		var filePath = Path.Combine(fileBaseDir, "file.dat");
		File.WriteAllBytes(filePath, original);

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			var chunk1 = new byte[] { 1, 2, 3 };
			var chunk2 = new byte[] { 4, 5, 6 };
			using (var transaction = new FileTransaction(txnFile)) {
				var file = transaction.EnlistFile(filePath, 100, 1 * 100);

				file.AddRange(chunk1);
				transaction.Commit();
				// check no transaction files
				Assert.That(Tools.FileSystem.GetFiles(txnBaseDir).Count(), Is.EqualTo(0));
				file.AddRange(chunk2);
				transaction.Rollback();
			}
			Assert.That(File.ReadAllBytes(filePath), Is.EqualTo(original.Concat(chunk1)));
		}
	}


	[Test]
	public void Sequential_RollbackCommit() {
		var RNG = new Random(1231);
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");

		var original = RNG.NextBytes(111);

		var filePath = Path.Combine(fileBaseDir, "file.dat");
		File.WriteAllBytes(filePath, original);

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			var chunk1 = new byte[] { 1, 2, 3 };
			var chunk2 = new byte[] { 4, 5, 6 };
			using (var transaction = new FileTransaction(txnFile)) {
				var file = transaction.EnlistFile(filePath, 100, 1 * 100);

				file.AddRange(chunk1);
				transaction.Rollback();
				// check no transaction files
				Assert.That(Tools.FileSystem.GetFiles(txnBaseDir).Count(), Is.EqualTo(0));
				file.AddRange(chunk2);
				transaction.Commit();
			}
			Assert.That(File.ReadAllBytes(filePath), Is.EqualTo(original.Concat(chunk2)));
		}
	}


	[Test]
	public void Sequential_RollbackRollback() {
		var RNG = new Random(1231);
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");

		var original = RNG.NextBytes(111);

		var filePath = Path.Combine(fileBaseDir, "file.dat");
		File.WriteAllBytes(filePath, original);

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			var chunk1 = new byte[] { 1, 2, 3 };
			var chunk2 = new byte[] { 4, 5, 6 };
			using (var transaction = new FileTransaction(txnFile)) {
				var file = transaction.EnlistFile(filePath, 100, 1 * 100);

				file.AddRange(chunk1);
				transaction.Rollback();
				// check no transaction files
				Assert.That(Tools.FileSystem.GetFiles(txnBaseDir).Count(), Is.EqualTo(0));
				file.AddRange(chunk2);
				transaction.Rollback();
			}
			Assert.That(File.ReadAllBytes(filePath), Is.EqualTo(original));
		}
	}


	[Test]
	public void NoDuplicateEnlistment() {
		var RNG = new Random(1231);
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");

		var file = Path.Combine(fileBaseDir, "file.dat");
		File.WriteAllBytes(file, RNG.NextBytes(111));

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			using (var transaction = new FileTransaction(txnFile)) {
				transaction.EnlistFile(file, 100, 1 * 100);
				Assert.Throws<InvalidOperationException>(() => transaction.EnlistFile(file, 10, 11));
			}
		}
	}

	[Test]
	public void NoDuplicateGlobalEnlistment() {
		var RNG = new Random(1231);
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile1 = Path.Combine(txnBaseDir, "Test1.txn");
		var txnFile2 = Path.Combine(txnBaseDir, "Test2.txn");

		var file = Path.Combine(fileBaseDir, "file.dat");
		File.WriteAllBytes(file, RNG.NextBytes(111));

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			using (var transaction1 = new FileTransaction(txnFile1))
			using (var transaction2 = new FileTransaction(txnFile2)) {
				transaction1.EnlistFile(file, 100, 1 * 100);
				Assert.Throws<InvalidOperationException>(() => transaction2.EnlistFile(file, 10, 11));
			}
		}
	}

	[Test]
	public void AnOpenViewOnOneFileStopsTheTransactionBeforeItChangesAnything([Values] bool commit) {
		// Two files with uncommitted appends, and a view open on the second
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var paths = new[] { "first.dat", "second.dat" }.Select(name => Path.Combine(fileBaseDir, name)).ToArray();
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			foreach (var path in paths)
				File.WriteAllBytes(path, new byte[] { 1, 2, 3 });
			using (var transaction = new FileTransaction(Path.Combine(txnBaseDir, "Test.txn"))) {
				var files = paths.Select(path => transaction.EnlistFile(path, 100, 100)).ToArray();
				foreach (var file in files)
					file.AddRange(new byte[] { 4, 5 });
				var view = files[1].EnterReadOnlySpanScope(0, 1);

				// The transaction refuses to end, and neither file is committed or rolled back
				try {
					Assert.That(() => EndTransaction(transaction, commit), Throws.InvalidOperationException);
					Assert.That(transaction.Status, Is.EqualTo(FileTransactionState.HasChanges));
					Assert.That(files.Select(file => file.Dirty), Is.All.True);
					Assert.That(files.Select(file => file.Count), Is.All.EqualTo(5));
				} finally {
					view.Dispose();
				}

				// Once the view closes the transaction ends normally
				EndTransaction(transaction, commit);
				Assert.That(transaction.Status, Is.EqualTo(FileTransactionState.Unchanged));
			}
			Assert.That(paths.Select(File.ReadAllBytes), Is.All.EqualTo(commit ? new byte[] { 1, 2, 3, 4, 5 } : new byte[] { 1, 2, 3 }));
		}
	}

	[Test]
	[Sequential]
	public void Integration_Commit([Values(1, 2, 7, 11)] int numFiles) {
		var expected = new List<List<byte>>();
		var files = new List<TransactionalFileMappedBuffer>();
		var RNG = new Random(1231);

		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
				// create arrays
				expected = new List<List<byte>>();
				for (var i = 0; i < numFiles; i++) {
					var filename = Path.Combine(fileBaseDir, $"File{i}.dat");
					var pageSize = i * i + 1;
					var maxOpenPages = i / 2 + 1;
					var maxCapacity = pageSize * (i + 1);

					// every odd file is new, even is pre-created
					expected.Add(new List<byte>());
					if (i % 2 == 0) {
						var startBytes = RNG.NextBytes(maxCapacity / 2);
						File.WriteAllBytes(filename, startBytes);
						expected[i].AddRange(startBytes);
					}
					files.Add(transaction.EnlistFile(filename, pageSize, maxOpenPages * pageSize));
				}

				// Mutate all the files 100 times, commit every 10 times
				for (var j = 0; j < 100; j++) {
					for (var i = 0; i < numFiles; i++) {
						var pageSize = i * i + 1;
						var maxCapacity = pageSize * (i + 1);
						var file = files[i];
						var expectedArr = expected[i];
						MutateLists(expectedArr, file, maxCapacity, RNG);
					}
				}

				// final commit
				transaction.Commit();
			}

			// check no transaction junk
			Assert.That(Tools.FileSystem.GetFiles(txnBaseDir).Count(), Is.EqualTo(0));

			// check files match expected
			for (var i = 0; i < numFiles; i++) {
				var filename = Path.Combine(fileBaseDir, $"File{i}.dat");
				Assert.That(File.ReadAllBytes(filename), Is.EqualTo(expected[i]));
			}
		}
	}

	[Test]
	[Sequential]
	public void Integration_ResumeCommit([Values(1, 2, 7, 11)] int numFiles) {
		var expected = new List<List<byte>>();
		var files = new List<TransactionalFileMappedBuffer>();
		var RNG = new Random(1231);

		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var tmpDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir, tmpDir))) {
			using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
				// create arrays
				expected = new List<List<byte>>();
				for (var i = 0; i < numFiles; i++) {
					var filename = Path.Combine(fileBaseDir, $"File{i}.dat");
					var pageSize = i * i + 1;
					var maxOpenPages = i / 2 + 1;
					var maxCapacity = pageSize * (i + 1);

					// every odd file is new, even is pre-created
					expected.Add(new List<byte>());
					if (i % 2 == 0) {
						var startBytes = RNG.NextBytes(maxCapacity / 2);
						File.WriteAllBytes(filename, startBytes);
						expected[i].AddRange(startBytes);
					}
					files.Add(transaction.EnlistFile(filename, pageSize, maxOpenPages * pageSize));
				}

				// Mutate all the files 100 times, commit every 10 times
				for (var j = 0; j < 100; j++) {
					for (var i = 0; i < numFiles; i++) {
						var pageSize = i * i + 1;
						var maxCapacity = pageSize * (i + 1);
						var file = files[i];
						var expectedArr = expected[i];
						MutateLists(expectedArr, file, maxCapacity, RNG);
					}
				}
				// Flush all in-mem updates to disk
				transaction.Flush();

				// Hack: Set transaction to committing state for simulating a power outtage
				Tools.Reflection.SetPropertyValue(transaction, "Status", FileTransactionState.Committing);
				Tools.Reflection.InvokeMethod(transaction, "SaveHeader");

				// Backup current "committing" txn state to tmp folder 
				Tools.FileSystem.CopyDirectory(txnBaseDir, tmpDir);

				// Rollback everything 
				Tools.Reflection.SetPropertyValue(transaction, "Status", FileTransactionState.HasChanges);
				Tools.Reflection.InvokeMethod(transaction, "SaveHeader");
				transaction.Rollback();
			}
			// Now we restore the backed up "comitting" folder to
			// simulate a power outage in middle of commit.
			Tools.FileSystem.CopyDirectory(tmpDir, txnBaseDir);

			// Reload transaction file should resume prior commit
			using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
				// Checks transaction is empty and usable (resumption was done in constructor)
				Assert.That(transaction.Status, Is.EqualTo(FileTransactionState.Unchanged));
				Assert.That(transaction.EnlistedFiles, Is.Empty);
			}

			// check no transaction junk
			Assert.That(Tools.FileSystem.GetFiles(txnBaseDir).Count(), Is.EqualTo(0));

			// check files match expected
			for (var i = 0; i < numFiles; i++) {
				var filename = Path.Combine(fileBaseDir, $"File{i}.dat");
				var fileData = File.ReadAllBytes(filename);
				Assert.That(fileData, Is.EqualTo(expected[i]));
			}
		}
	}

	[Test]
	[Sequential]
	public void Integration_Rollback([Values(1, 2, 7, 11)] int numFiles) {
		List<List<byte>> original;
		var expected = new List<List<byte>>();
		var files = new List<TransactionalFileMappedBuffer>();
		var RNG = new Random(1231);

		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
				// create arrays
				expected = new List<List<byte>>();
				for (var i = 0; i < numFiles; i++) {
					var filename = Path.Combine(fileBaseDir, $"File{i}.dat");
					var pageSize = i * i + 1;
					var maxOpenPages = i / 2 + 1;
					var maxCapacity = pageSize * (i + 1);

					// every odd file is new, even is pre-created
					expected.Add(new List<byte>());
					if (i % 2 == 0) {
						var startBytes = RNG.NextBytes(maxCapacity / 2);
						if (startBytes.Any()) {
							File.WriteAllBytes(filename, startBytes);
							expected[i].AddRange(startBytes);
						}
					}
					files.Add(transaction.EnlistFile(filename, pageSize, maxOpenPages * pageSize));
				}

				// Original is a clone of expected before mutations
				original = expected.Select(l => l.Select(b => b).ToList()).ToList();

				// Mutate all the files 100 times, commit every 10 times
				for (var j = 0; j < 100; j++) {
					for (var i = 0; i < numFiles; i++) {
						var pageSize = i * i + 1;
						var maxCapacity = pageSize * (i + 1);
						var file = files[i];
						var expectedArr = expected[i];
						MutateLists(expectedArr, file, maxCapacity, RNG);
					}
				}

				// final commit
				transaction.Rollback();
			}

			// check no transaction junk
			Assert.That(Tools.FileSystem.GetFiles(txnBaseDir).Count(), Is.EqualTo(0));

			// check files match expected
			for (var i = 0; i < numFiles; i++) {
				var filename = Path.Combine(fileBaseDir, $"File{i}.dat");
				Assert.That(File.ReadAllBytes(filename), Is.EqualTo(original[i]));
			}
		}
	}

	[Test]
	[Sequential]
	public void Integration_ResumeRollback([Values(1, 2, 7, 11)] int numFiles) {
		List<List<byte>> original;
		var expected = new List<List<byte>>();
		var files = new List<TransactionalFileMappedBuffer>();
		var RNG = new Random(1231);

		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var tmpDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir, tmpDir))) {
			using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
				// create arrays
				expected = new List<List<byte>>();
				for (var i = 0; i < numFiles; i++) {
					var filename = Path.Combine(fileBaseDir, $"File{i}.dat");
					var pageSize = i * i + 1;
					var maxOpenPages = i / 2 + 1;
					var maxCapacity = pageSize * (i + 1);

					// every odd file is new, even is pre-created
					expected.Add(new List<byte>());
					if (i % 2 == 0) {
						var startBytes = RNG.NextBytes(maxCapacity / 2);
						File.WriteAllBytes(filename, startBytes);
						expected[i].AddRange(startBytes);
					}
					files.Add(transaction.EnlistFile(filename, pageSize, maxOpenPages * pageSize));
				}

				// Original is a clone of expected before mutations
				original = expected.Select(l => l.Select(b => b).ToList()).ToList();

				// Mutate all the files 100 times, commit every 10 times
				for (var j = 0; j < 100; j++) {
					for (var i = 0; i < numFiles; i++) {
						var pageSize = i * i + 1;
						var maxCapacity = pageSize * (i + 1);
						var file = files[i];
						var expectedArr = expected[i];
						MutateLists(expectedArr, file, maxCapacity, RNG);
					}
				}
				// Flush all in-mem updates to disk
				transaction.Flush();

				// Hack: Set transaction to RollingBack state for simulating a power outage
				Tools.Reflection.SetPropertyValue(transaction, "Status", FileTransactionState.RollingBack);
				Tools.Reflection.InvokeMethod(transaction, "SaveHeader");

				// Backup current "committing" txn state to tmp folder 
				Tools.FileSystem.CopyDirectory(txnBaseDir, tmpDir);

				// Rollback everything 
				Tools.Reflection.SetPropertyValue(transaction, "Status", FileTransactionState.HasChanges);
				Tools.Reflection.InvokeMethod(transaction, "SaveHeader");
				transaction.Rollback();
			}
			// Now we restore the backed up "comitting" folder to
			// simulate a power outage in middle of commit.
			Tools.FileSystem.CopyDirectory(tmpDir, txnBaseDir);

			// Reload transaction file should resume prior rollback
			using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
				// Checks transaction is empty and usable (resumption was done in constructor)
				Assert.That(transaction.Status, Is.EqualTo(FileTransactionState.Unchanged));
				Assert.That(transaction.EnlistedFiles, Is.Empty);
			}

			// check no transaction junk
			Assert.That(Tools.FileSystem.GetFiles(txnBaseDir).Count(), Is.EqualTo(0));

			// check files are unchanged
			for (var i = 0; i < numFiles; i++) {
				var filename = Path.Combine(fileBaseDir, $"File{i}.dat");
				var fileData = File.ReadAllBytes(filename);
				Assert.That(fileData, Is.EqualTo(original[i]));
			}
		}
	}

	/// <summary>
	/// Keeps the header of a commit that failed part way through writing an enlisted file, and the file's uncommitted pages, when the transaction is disposed, so
	/// the next transaction over the header finishes the commit instead of leaving the file with some new pages and some old ones.
	/// </summary>
	[Test]
	public void FailedCommitIsFinishedByTheNextTransaction() {
		// The file holds four pages of ones, which the transaction replaces with twos
		const int pageSize = 16;
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");
		var filePath = Path.Combine(fileBaseDir, "file.dat");
		File.WriteAllBytes(filePath, Tools.Array.Gen(4 * pageSize, (byte)1));
		var newData = Tools.Array.Gen(4 * pageSize, (byte)2);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			// Writing the last page into the file fails once the commit began, and the transaction is disposed after the failure
			using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
				var file = transaction.EnlistFile(filePath, pageSize, 1 * pageSize);
				file.UpdateRange(0, newData);
				using var heldPage = TransactionalFileMappedBufferTests.HoldPageFileOnCommitting(file, txnBaseDir, 3);
				Assert.That(() => transaction.Commit(), Throws.InstanceOf<IOException>());
			}
			Assert.That(File.Exists(txnFile), Is.True);

			// The next transaction over the header finishes the commit and leaves nothing behind
			new FileTransaction(txnFile, txnBaseDir).Dispose();
			Assert.That(File.ReadAllBytes(filePath), Is.EqualTo(newData));
			Assert.That(Tools.FileSystem.GetFiles(txnBaseDir), Is.Empty);
		}
	}

	/// <summary>
	/// Releases the files it enlisted when resuming a transaction from its header fails, so a later attempt enlists them again and finishes the commit.
	/// </summary>
	[Test]
	public void FailedResumeReleasesTheEnlistedFiles() {
		// A crash interrupted the commit of four pages of twos over four pages of ones
		const int pageSize = 16;
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var savedDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");
		var filePath = Path.Combine(fileBaseDir, "file.dat");
		File.WriteAllBytes(filePath, Tools.Array.Gen(4 * pageSize, (byte)1));
		var newData = Tools.Array.Gen(4 * pageSize, (byte)2);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir, savedDir))) {
			string lastPageFile;
			using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
				var file = transaction.EnlistFile(filePath, pageSize, 1 * pageSize);
				file.UpdateRange(0, newData);
				transaction.Flush();
				lastPageFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(
					txnBaseDir,
					file.FileID,
					TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage,
					3
				);
				Tools.Reflection.SetPropertyValue(transaction, "Status", FileTransactionState.Committing);
				Tools.Reflection.InvokeMethod(transaction, "SaveHeader");
				Tools.FileSystem.CopyDirectory(txnBaseDir, savedDir);
				Tools.Reflection.SetPropertyValue(transaction, "Status", FileTransactionState.HasChanges);
				transaction.Rollback();
			}
			Tools.FileSystem.CopyDirectory(savedDir, txnBaseDir);

			// Resuming fails while the last page's file is held, and leaves the file free
			using (new FileStream(lastPageFile, FileMode.Open, FileAccess.Read, FileShare.None))
				Assert.That(() => new FileTransaction(txnFile, txnBaseDir), Throws.InstanceOf<IOException>());
			Assert.That(FileTransaction.IsEnlisted(filePath), Is.False);
			using (File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
			}

			// A later attempt finishes the commit
			new FileTransaction(txnFile, txnBaseDir).Dispose();
			Assert.That(File.ReadAllBytes(filePath), Is.EqualTo(newData));
			Assert.That(Tools.FileSystem.GetFiles(txnBaseDir), Is.Empty);
		}
	}

	/// <summary>
	/// Stops recording the changes of a file once it is delisted, so a file that stays open after its transaction ends writes no header of that transaction again.
	/// </summary>
	[Test]
	public void DelistedFileIsNoLongerRecordedInTheHeader() {
		// The caller keeps its file open, and enlists it in a transaction that commits and ends
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");
		var filePath = Path.Combine(fileBaseDir, "file.dat");
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(filePath, txnBaseDir, 100, 1 * 100))) {
				if (file.RequiresLoad)
					file.Load();
				using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
					transaction.EnlistFile(file, false);
					file.AddRange(new byte[] { 1, 2, 3 });
					transaction.Commit();
				}

				// The file's later changes write no header, and it commits them itself
				file.AddRange(new byte[] { 4, 5, 6 });
				Assert.That(File.Exists(txnFile), Is.False);
				file.Commit();
			}

			// The closed file holds both changes
			Assert.That(File.ReadAllBytes(filePath), Is.EqualTo(new byte[] { 1, 2, 3, 4, 5, 6 }));
		}
	}

	/// <summary>
	/// Commits a change that only shortens an enlisted file, which deletes pages without writing any, so the file stays short once the transaction and the
	/// file are closed.
	/// </summary>
	[Test]
	public void ATruncationAloneIsCommitted() {
		// A file of three pages is enlisted and cut to its first page
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");
		var filePath = Path.Combine(fileBaseDir, "file.dat");
		var original = new Random(31337).NextBytes(300);
		File.WriteAllBytes(filePath, original);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
				var file = transaction.EnlistFile(filePath, 100, 3 * 100);
				file.RemoveRange(100, 200);
				Assert.That(transaction.Status, Is.EqualTo(FileTransactionState.HasChanges));
				transaction.Commit();
			}

			// The closed file holds the first page alone
			Assert.That(File.ReadAllBytes(filePath), Is.EqualTo(original.Take(100)));
		}
	}

	/// <summary>
	/// Finishes on resume a commit that failed at its first file while a later file held a move inside it, so the moved file is committed with the others
	/// instead of rolled back.
	/// </summary>
	[Test]
	public void ACommitThatFailsBeforeAMovedFileIsFinishedWithIt([Values] bool insert) {
		// Two files of three pages: the first gets one byte, the second one byte inserted (a move) or written in place
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");
		var firstPath = Path.Combine(fileBaseDir, "first.dat");
		var secondPath = Path.Combine(fileBaseDir, "second.dat");
		File.WriteAllBytes(firstPath, new byte[300]);
		File.WriteAllBytes(secondPath, new byte[300]);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			using (var transaction = new FileTransaction(txnFile, txnBaseDir)) {
				var first = transaction.EnlistFile(firstPath, 100, 3 * 100);
				var second = transaction.EnlistFile(secondPath, 100, 3 * 100);
				first.UpdateRange(0, new byte[] { 0xAA });
				if (insert)
					second.InsertRange(10, new byte[] { 0xBB });
				else
					second.UpdateRange(10, new byte[] { 0xBB });

				// The first file's commit fails after the header records the commit, before the second file's commit begins
				first.Committing += () => throw new IOException("The first file cannot be committed");
				Assert.That(() => transaction.Commit(), Throws.InstanceOf<IOException>());
			}
			Assert.That(File.Exists(txnFile), Is.True);

			// The next transaction over the header commits both files
			new FileTransaction(txnFile, txnBaseDir).Dispose();
			var firstBytes = File.ReadAllBytes(firstPath);
			var secondBytes = File.ReadAllBytes(secondPath);
			Assert.That(firstBytes[0], Is.EqualTo(0xAA));
			Assert.That(secondBytes[10], Is.EqualTo(0xBB));
			Assert.That(secondBytes.Length, Is.EqualTo(insert ? 301 : 300));
			Assert.That(Tools.FileSystem.GetFiles(txnBaseDir), Is.Empty);
		}
	}

	/// <summary>
	/// Refuses to end while a view is open on a file it closes, before it delists any file, so every file stays enlisted until the view closes and the
	/// transaction ends.
	/// </summary>
	[Test]
	public void AnOpenViewStopsTheTransactionEndingBeforeItReleasesAnyFile() {
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var txnFile = Path.Combine(txnBaseDir, "Test.txn");
		var firstPath = Path.Combine(fileBaseDir, "first.dat");
		var secondPath = Path.Combine(fileBaseDir, "second.dat");
		File.WriteAllBytes(firstPath, new byte[100]);
		File.WriteAllBytes(secondPath, new byte[100]);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, txnBaseDir))) {
			var transaction = new FileTransaction(txnFile, txnBaseDir);
			var first = transaction.EnlistFile(firstPath, 100, 100);
			transaction.EnlistFile(secondPath, 100, 100);

			// A view on the first file stops the transaction ending, and both files stay enlisted
			using (first.EnterReadOnlySpanScope(0, 1)) {
				Assert.That(() => transaction.Dispose(), Throws.InvalidOperationException);
				Assert.That(FileTransaction.IsEnlisted(firstPath), Is.True);
				Assert.That(FileTransaction.IsEnlisted(secondPath), Is.True);
			}

			// Once the view closes the transaction ends and releases both
			transaction.Dispose();
			Assert.That(FileTransaction.IsEnlisted(firstPath), Is.False);
			Assert.That(FileTransaction.IsEnlisted(secondPath), Is.False);
		}
	}

	private static void EndTransaction(FileTransaction transaction, bool commit) {
		// Commit or roll back as the test case asks
		if (commit)
			transaction.Commit();
		else
			transaction.Rollback();
	}

	private void MutateLists(List<byte> expected, TransactionalFileMappedBuffer file, int maxCapacity, Random RNG) {
		// add a random amount
		var remainingCapacity = maxCapacity - file.Count;
		var newItemsCount = RNG.Next(0, (int)remainingCapacity + 1);
		IEnumerable<byte> newItems = RNG.NextBytes(newItemsCount);
		file.AddRange(newItems);
		expected.AddRange(newItems);

		// update a random amount
		if (file.Count > 0) {
			var range = RNG.NextRange((int)file.Count);
			newItems = RNG.NextBytes(range.End - range.Start + 1);
			expected.UpdateRangeSequentially(range.Start, newItems);
			file.UpdateRange(range.Start, newItems);

			// shuffle a random amount
			range = RNG.NextRange((int)file.Count);
			newItems = file.ReadRange(range.Start, range.End - range.Start + 1);
			var expectedNewItems = expected.GetRange(range.Start, range.End - range.Start + 1);

			range = RNG.NextRange((int)file.Count, rangeLength: newItems.Count());
			expected.UpdateRangeSequentially(range.Start, expectedNewItems);
			file.UpdateRange(range.Start, newItems);

			// remove a random amount (FROM END OF LIST)
			range = new ValueRange<int>(RNG.Next(0, (int)file.Count), (int)file.Count - 1);
			file.RemoveRange(range.Start, range.End - range.Start + 1);
			expected.RemoveRange(range.Start, range.End - range.Start + 1);
		}
	}

}

