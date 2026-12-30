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
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// What a transactional file does while another program holds one of its page files for a moment, as a scanner, an indexer or a backup
/// does. A reader that lets others write and delete is not noticed. A reader that refuses an open or a deletion makes the operation fail
/// at once, nothing is waited for, and the transaction is left so that the same call, or opening the file again, finishes it.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class TransactionalFileSharingTests {

	/// <summary>A reader that lets everybody else read, write and delete, which is how a scanner opens a file.</summary>
	private const FileShare Polite = FileShare.ReadWrite | FileShare.Delete;

	/// <summary>A reader that lets others read and write but not delete, which is how many small tools open a file.</summary>
	private const FileShare NoDeletion = FileShare.ReadWrite;

	/// <summary>
	/// The first save of a page copies the page's committed bytes into its file of uncommitted bytes, which it opens to truncate. A
	/// reader that shares everything must not stop that.
	/// </summary>
	[Test]
	public void APoliteReaderDoesNotStopTheFirstSaveOfAPage() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(20, 1).AsSpan());
		using (store.HoldPageFilesWhileSaving(Polite))
			Assert.That(() => store.Buffer.Flush(), Throws.Nothing);
		store.Buffer.Commit();
		Assert.That(store.Reopened(), Is.EqualTo(Bytes(20, 1)));
	}

	/// <summary>A later save of the same page opens its file of uncommitted bytes to write. A reader that shares everything must not stop that.</summary>
	[Test]
	public void APoliteReaderDoesNotStopALaterSaveOfAPage() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(20, 1).AsSpan());
		store.Buffer.Flush();
		store.Buffer.UpdateRange(0, Bytes(20, 2).AsSpan());
		using (store.HoldPageFilesWhileSaving(Polite))
			Assert.That(() => store.Buffer.Flush(), Throws.Nothing);
		store.Buffer.Commit();
		Assert.That(store.Reopened(), Is.EqualTo(Bytes(20, 2)));
	}

	/// <summary>A reader that shares everything holds every page file while the transaction commits, and is not noticed.</summary>
	[Test]
	public void APoliteReaderDoesNotStopACommit() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(20, 1).AsSpan());
		store.Buffer.Flush();
		using (store.HoldPageFiles(Polite))
			Assert.That(() => store.Buffer.Commit(), Throws.Nothing);
		Assert.That(Read(store.Buffer), Is.EqualTo(Bytes(20, 1)));
		Assert.That(store.Reopened(), Is.EqualTo(Bytes(20, 1)));
	}

	/// <summary>
	/// A reader that shares nothing refuses the save whatever the transaction asks for. The save then fails, and once the reader is gone
	/// the same transaction commits what it holds.
	/// </summary>
	[Test]
	public void AfterARefusedSaveTheTransactionStillCommits() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(20, 1).AsSpan());
		store.Buffer.Commit();
		store.Buffer.UpdateRange(0, Bytes(20, 2).AsSpan());
		using (store.HoldPageFilesWhileSaving(FileShare.None))
			Assert.That(() => store.Buffer.Flush(), Throws.InstanceOf<IOException>());
		Assert.That(() => store.Buffer.Commit(), Throws.Nothing);
		Assert.That(Read(store.Buffer), Is.EqualTo(Bytes(20, 2)));
		Assert.That(store.Reopened(), Is.EqualTo(Bytes(20, 2)));
	}

	/// <summary>After a refused save, and once the reader is gone, the same transaction rolls back to what was committed.</summary>
	[Test]
	public void AfterARefusedSaveTheTransactionStillRollsBack() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(20, 1).AsSpan());
		store.Buffer.Commit();
		store.Buffer.UpdateRange(0, Bytes(20, 2).AsSpan());
		using (store.HoldPageFilesWhileSaving(FileShare.None))
			Assert.That(() => store.Buffer.Flush(), Throws.InstanceOf<IOException>());
		Assert.That(() => store.Buffer.Rollback(), Throws.Nothing);
		Assert.That(Read(store.Buffer), Is.EqualTo(Bytes(20, 1)));
		Assert.That(store.Reopened(), Is.EqualTo(Bytes(20, 1)));
	}

	/// <summary>
	/// A reader that does not share deletion holds the page files while the transaction rolls back, which no way of opening cures on
	/// Windows. The rollback is refused, the list refuses other work, and rolling back again once the reader is gone finishes it.
	/// </summary>
	[Test]
	[Platform("Win")]
	public void ARefusedRollbackIsFinishedByRollingBackAgain() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(20, 1).AsSpan());
		store.Buffer.Commit();
		store.Buffer.UpdateRange(0, Bytes(20, 2).AsSpan());
		store.Buffer.AddRange(Bytes(9, 3).AsSpan());
		store.Buffer.Flush();
		using (store.HoldPageFiles(NoDeletion)) {
			Assert.That(() => store.Buffer.Rollback(), Throws.InstanceOf<AggregateException>());
			// Refused again while the reader is there, and nothing is waited for
			Assert.That(() => store.Buffer.Rollback(), Throws.InstanceOf<AggregateException>());
		}
		Assert.That(() => store.Buffer.Count, Throws.InvalidOperationException);
		Assert.That(() => store.Buffer.AddRange(Bytes(1, 9).AsSpan()), Throws.InvalidOperationException);
		Assert.That(() => store.Buffer.Commit(), Throws.InvalidOperationException);
		Assert.That(() => store.Buffer.Rollback(), Throws.Nothing);
		Assert.That(Read(store.Buffer), Is.EqualTo(Bytes(20, 1)));
		Assert.That(store.PageFiles(), Is.Empty);
		Assert.That(store.Reopened(), Is.EqualTo(Bytes(20, 1)));
	}

	/// <summary>
	/// After a refused rollback the list is disposed while the reader still holds the page files. Disposing reports the refusal and still
	/// releases the file, and opening the file again finishes the rollback.
	/// </summary>
	[Test]
	[Platform("Win")]
	public void ARefusedRollbackIsFinishedWhenTheFileIsOpenedAgain() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(20, 1).AsSpan());
		store.Buffer.Commit();
		store.Buffer.UpdateRange(4, Bytes(10, 2).AsSpan());
		store.Buffer.RemoveRange(15, 5);
		store.Buffer.Flush();
		using (store.HoldPageFiles(NoDeletion)) {
			Assert.That(() => store.Buffer.Rollback(), Throws.InstanceOf<AggregateException>());
			Assert.That(() => store.Buffer.Dispose(), Throws.InstanceOf<AggregateException>());
			Assert.That(() => File.Open(store.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None).Dispose(), Throws.Nothing, "Disposing must release the file.");
		}
		Assert.That(File.ReadAllBytes(store.Path), Is.EqualTo(Bytes(20, 1)), "A rollback never writes the file.");
		Assert.That(store.Reopened(), Is.EqualTo(Bytes(20, 1)));
		Assert.That(store.PageFiles(), Is.Empty);
	}

	/// <summary>
	/// A list that is disposed with uncommitted pages rolls them back. When a reader refuses that, disposing reports it and releases the
	/// file, and the next open finishes the rollback: the pages that were left never become part of a later transaction.
	/// </summary>
	[Test]
	[Platform("Win")]
	public void DisposingReleasesTheFileWhenItsRollbackIsRefused() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(20, 1).AsSpan());
		store.Buffer.Commit();
		store.Buffer.AddRange(Bytes(12, 2).AsSpan());
		store.Buffer.Flush();
		using (store.HoldPageFiles(NoDeletion)) {
			Assert.That(() => store.Buffer.Dispose(), Throws.InstanceOf<AggregateException>());
			Assert.That(() => File.Open(store.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None).Dispose(), Throws.Nothing, "Disposing must release the file.");
		}
		Assert.That(store.Reopened(), Is.EqualTo(Bytes(20, 1)));
		Assert.That(store.PageFiles(), Is.Empty);
	}

	/// <summary>
	/// A reader that does not share deletion holds the page files while the transaction commits. The pages are written into the file,
	/// their files cannot be removed, and the commit is refused. It cannot be rolled back then, and committing again once the reader is
	/// gone finishes it.
	/// </summary>
	[Test]
	[Platform("Win")]
	public void ARefusedCommitIsFinishedByCommittingAgain() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(20, 1).AsSpan());
		store.Buffer.Commit();
		store.Buffer.UpdateRange(0, Bytes(20, 2).AsSpan());
		store.Buffer.AddRange(Bytes(9, 3).AsSpan());
		store.Buffer.Flush();
		var expected = Bytes(20, 2).Concat(Bytes(9, 3)).ToArray();
		using (store.HoldPageFiles(NoDeletion)) {
			Assert.That(() => store.Buffer.Commit(), Throws.InstanceOf<AggregateException>());
			Assert.That(() => store.Buffer.Commit(), Throws.InstanceOf<AggregateException>());
		}
		Assert.That(() => store.Buffer.Count, Throws.InvalidOperationException);
		Assert.That(() => store.Buffer.Rollback(), Throws.InvalidOperationException, "A commit that began can only be finished.");
		Assert.That(() => store.Buffer.Commit(), Throws.Nothing);
		Assert.That(Read(store.Buffer), Is.EqualTo(expected));
		Assert.That(store.PageFiles(), Is.Empty);
		Assert.That(store.Reopened(), Is.EqualTo(expected));
	}

	/// <summary>
	/// After a refused commit that shortened the file, the list is disposed while the reader still holds the page files. Disposing
	/// releases the file and keeps the commit, and opening the file again finishes it.
	/// </summary>
	[Test]
	[Platform("Win")]
	public void ARefusedCommitIsFinishedWhenTheFileIsOpenedAgain() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(30, 1).AsSpan());
		store.Buffer.Commit();
		store.Buffer.UpdateRange(2, Bytes(10, 2).AsSpan());
		store.Buffer.RemoveRange(13, 17);
		store.Buffer.Flush();
		var expected = Bytes(2, 1).Concat(Bytes(10, 2)).Concat(Bytes(1, 1)).ToArray();
		using (store.HoldPageFiles(NoDeletion)) {
			Assert.That(() => store.Buffer.Commit(), Throws.InstanceOf<AggregateException>());
			Assert.That(() => store.Buffer.Dispose(), Throws.Nothing, "A commit that began is kept for the next open.");
			Assert.That(() => File.Open(store.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None).Dispose(), Throws.Nothing, "Disposing must release the file.");
		}
		Assert.That(store.Reopened(), Is.EqualTo(expected));
		Assert.That(store.PageFiles(), Is.Empty);
	}

	/// <summary>
	/// A reader that shares nothing holds the page files when the commit starts to copy them into the file. The commit is refused part
	/// way, and committing again once the reader is gone finishes it.
	/// </summary>
	[Test]
	public void ACommitThatCannotReadAPageFileIsFinishedByCommittingAgain() {
		using var store = new Store();
		store.Buffer.AddRange(Bytes(20, 1).AsSpan());
		store.Buffer.Commit();
		store.Buffer.UpdateRange(0, Bytes(20, 2).AsSpan());
		store.Buffer.AddRange(Bytes(9, 3).AsSpan());
		store.Buffer.Flush();
		var expected = Bytes(20, 2).Concat(Bytes(9, 3)).ToArray();
		using (store.HoldPageFiles(FileShare.None))
			Assert.That(() => store.Buffer.Commit(), Throws.InstanceOf<IOException>());
		Assert.That(() => store.Buffer.Rollback(), Throws.InvalidOperationException, "A commit that began can only be finished.");
		Assert.That(() => store.Buffer.Commit(), Throws.Nothing);
		Assert.That(Read(store.Buffer), Is.EqualTo(expected));
		Assert.That(store.PageFiles(), Is.Empty);
		Assert.That(store.Reopened(), Is.EqualTo(expected));
	}

	/// <summary>
	/// A reader thread opens, reads and closes every page file it sees while transactions grow, shrink, commit and roll back the file. A
	/// commit or rollback that is refused is called again until the reader is out of the way, which decides the transaction, and a write
	/// that is refused is rolled back. After every transaction the list holds exactly what was committed, at the end the file does too,
	/// and the only failure ever seen is a refused file. A reader that shares everything is not noticed at all.
	/// </summary>
	[TestCase(Polite, TestName = "ManyTransactionsBesideAPoliteReader")]
	[TestCase(NoDeletion, TestName = "ManyTransactionsBesideAReaderThatDoesNotShareDeletion")]
	public void ManyTransactionsBesideAReader(FileShare share) {
		using var store = new Store();
		var expected = new List<byte>();
		var failures = new Dictionary<string, int>();
		var opens = 0L;
		using var stop = new CancellationTokenSource();
		var reader = Task.Run(() => {
			var block = new byte[4096];
			while (!stop.IsCancellationRequested) {
				foreach (var file in store.PageFiles()) {
					try {
						using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, share);
						stream.Read(block, 0, block.Length);
						Interlocked.Increment(ref opens);
					} catch (IOException) {
						// The file went away or is held; a scanner moves on too
					} catch (UnauthorizedAccessException) {
						// A file that is being deleted
					}
				}
			}
		});

		// Calls the commit or rollback until the reader is out of its way. The test repeats the call, the Framework never does.
		bool Finish(Action commitOrRollback, string name) {
			for (var tries = 0; tries < 200; tries++) {
				try {
					commitOrRollback();
					return true;
				} catch (Exception error) {
					Count(failures, $"in {name}: {Describe(error)}");
					Thread.Yield();
				}
			}
			return false;
		}

		var random = new Random(31337);
		var broken = (string)null;
		var rounds = 0;
		try {
			for (; rounds < 400 && broken is null; rounds++) {
				var attempt = new List<byte>(expected);
				var written = false;
				try {
					if (attempt.Count > 24 && random.Next(3) == 0) {
						var remove = random.Next(1, attempt.Count / 2);
						store.Buffer.RemoveRange(attempt.Count - remove, remove);
						attempt.RemoveRange(attempt.Count - remove, remove);
					} else {
						var add = Bytes(random.Next(1, 40), (byte)rounds);
						store.Buffer.AddRange(add.AsSpan());
						attempt.AddRange(add);
					}
					if (attempt.Count > 0) {
						var at = random.Next(attempt.Count);
						store.Buffer.UpdateRange(at, new[] { (byte)(rounds * 7) }.AsSpan());
						attempt[at] = (byte)(rounds * 7);
					}
					written = true;
				} catch (Exception error) {
					Count(failures, "in write: " + Describe(error));
				}
				if (written && random.Next(5) != 0) {
					if (!Finish(store.Buffer.Commit, "commit"))
						broken = $"Round {rounds}: the commit was never finished.";
					expected = attempt;
				} else if (!Finish(store.Buffer.Rollback, "rollback")) {
					broken = $"Round {rounds}: the rollback was never finished.";
				}
				if (broken is null) {
					var now = Read(store.Buffer);
					if (!now.SequenceEqual(expected))
						broken = $"Round {rounds}: the list holds {now.Length} bytes that differ from the {expected.Count} committed ones.";
				}
			}
		} finally {
			stop.Cancel();
			reader.Wait();
		}
		TestContext.Out.WriteLine($"rounds {rounds}, reader opens {opens}, refusals {failures.Values.Sum()}");
		foreach (var failure in failures.OrderByDescending(pair => pair.Value))
			TestContext.Out.WriteLine($"{failure.Value,5}  {failure.Key}");
		Assert.That(broken, Is.Null);
		Assert.That(store.Reopened(), Is.EqualTo(expected.ToArray()));
		Assert.That(store.PageFiles(), Is.Empty);
		Assert.That(failures.Keys.Where(key => !key.Contains(nameof(IOException)) && !key.Contains(nameof(UnauthorizedAccessException))), Is.Empty,
			"Besides a refused file nothing may fail.");
		if (share == Polite)
			Assert.That(failures, Is.Empty, "A reader that shares everything must not be noticed.");
	}

	private static byte[] Bytes(int count, byte value) => Enumerable.Repeat(value, count).ToArray();

	private static byte[] Read(TransactionalFileMappedBuffer buffer) => buffer.ReadRange(0, buffer.Count).ToArray();

	private static void Count(Dictionary<string, int> counts, string key) => counts[key] = counts.GetValueOrDefault(key) + 1;

	// The exception with the Framework's own frame it came through, which names the call that was refused.
	private static string Describe(Exception error) {
		while (error is AggregateException aggregate && aggregate.InnerExceptions.Count > 0)
			error = aggregate.InnerExceptions[0];
		var frames = (error.StackTrace ?? string.Empty).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && !line.Contains("Tests.")).ToArray();
		var frame = frames.FirstOrDefault(line => line.Contains("Sphere10.Framework.")) ?? frames.LastOrDefault();
		var at = frame is null ? string.Empty : " at " + frame.Split(" in ")[0].Replace("at ", string.Empty).Split('(')[0];
		var message = error.Message.Length > 70 ? error.Message[..70] : error.Message;
		return $"{error.GetType().Name}{at}: {System.Text.RegularExpressions.Regex.Replace(message, @"'[^']*'", "'...'")}";
	}

	/// <summary>A transactional buffer of 8-byte pages in a folder of its own.</summary>
	private sealed class Store : IDisposable {
		private readonly string _directory = Tools.FileSystem.GetTempEmptyDirectory(true);
		private readonly TransactionalFileDescriptor _descriptor;

		public Store() {
			Path = System.IO.Path.Combine(_directory, "data.bin");
			_descriptor = TransactionalFileDescriptor.From(Path, 8, 32);
			Buffer = new TransactionalFileMappedBuffer(_descriptor);
			if (Buffer.RequiresLoad)
				Buffer.Load();
		}

		public string Path { get; }

		public TransactionalFileMappedBuffer Buffer { get; private set; }

		/// <summary>Every file beside the data file: the page files and the markers.</summary>
		public string[] PageFiles() {
			try {
				return Directory.Exists(_directory)
					? Directory.GetFiles(_directory, "*", SearchOption.AllDirectories).Where(file => file != Path).ToArray()
					: Array.Empty<string>();
			} catch (IOException) {
				return Array.Empty<string>();
			}
		}

		/// <summary>Opens every page file as another program would and holds them until the scope ends.</summary>
		public IDisposable HoldPageFiles(FileShare share) {
			var held = PageFiles().Select(file => new FileStream(file, FileMode.Open, FileAccess.Read, share)).ToList();
			Assert.That(held, Is.Not.Empty, "The case needs a page file to hold.");
			return new ActionDisposable(() => held.ForEach(stream => stream.Dispose()));
		}

		/// <summary>Holds the page files from the moment a page is about to be saved, when its file exists, until the scope ends.</summary>
		public IDisposable HoldPageFilesWhileSaving(FileShare share) {
			var held = new List<FileStream>();
			void Hold(object sender, IMemoryPage<byte> page) {
				foreach (var file in PageFiles())
					if (held.All(stream => stream.Name != file))
						held.Add(new FileStream(file, FileMode.Open, FileAccess.Read, share));
			}
			Buffer.PageSaving += Hold;
			return new ActionDisposable(() => {
				Buffer.PageSaving -= Hold;
				held.ForEach(stream => stream.Dispose());
				Assert.That(held, Is.Not.Empty, "The case needs a page file to hold.");
			});
		}

		/// <summary>Closes the buffer, unless a case closed it already, and reads the file with a new one.</summary>
		public byte[] Reopened() {
			if (!Buffer.Disposed)
				Buffer.Dispose();
			Buffer = new TransactionalFileMappedBuffer(_descriptor);
			if (Buffer.RequiresLoad)
				Buffer.Load();
			return Buffer.ReadRange(0, Buffer.Count).ToArray();
		}

		public void Dispose() {
			try {
				if (!Buffer.Disposed)
					Buffer.Dispose();
			} catch (Exception) {
				// A case that left the buffer broken has reported that already
			}
			Tools.Exceptions.ExecuteIgnoringException(() => Tools.FileSystem.DeleteDirectory(_directory));
		}
	}

	private sealed class ActionDisposable(Action action) : IDisposable {
		public void Dispose() => action();
	}
}
