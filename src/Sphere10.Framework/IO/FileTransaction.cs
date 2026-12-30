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

namespace Sphere10.Framework;

public class FileTransaction : IDisposable {
	private static readonly SynchronizedDictionary<string, TransactionalFileMappedBuffer> GloballyEnlistedFiles;
	private readonly IDictionary<string, FileDescriptor> _enlistedFiles;

	static FileTransaction() {
		GloballyEnlistedFiles = new SynchronizedDictionary<string, TransactionalFileMappedBuffer>();
	}

	public FileTransaction(string transactionHeaderFilePath)
		: this(transactionHeaderFilePath, Path.GetDirectoryName(transactionHeaderFilePath)) {
	}

	/// <summary>
	/// Starts a transaction whose header is written to <paramref name="transactionHeaderFilePath"/>, first finishing the transaction that a header already there
	/// records: a commit that began is finished, and anything else is rolled back.
	/// </summary>
	/// <remarks>
	/// Resuming that fails releases the files it enlisted and keeps the header, so a later transaction over the header resumes again. The files of a commit keep
	/// their uncommitted pages for it.
	/// </remarks>
	public FileTransaction(string transactionHeaderFilePath, string uncommittedPageFileDirectory) {
		_enlistedFiles = new Dictionary<string, FileDescriptor>();

		// Resume prior transaction if already exists, resume
		if (File.Exists(transactionHeaderFilePath)) {
			try {
				LoadHeader(transactionHeaderFilePath);
				switch (Status) {
					case FileTransactionState.Unchanged:
					case FileTransactionState.HasChanges:
					case FileTransactionState.RollingBack:
						ApplyRollback();
						DelistAll();
						break;
					case FileTransactionState.Committing:
						ApplyCommit();
						DelistAll();
						break;
					default:
						throw new ArgumentOutOfRangeException();
				}
			} catch {
				DelistAll();
				throw;
			}
		}
		Debug.Assert(!_enlistedFiles.Any());
		Status = FileTransactionState.Unchanged;
		TransactionHeaderFile = transactionHeaderFilePath;
		UncommittedPageFileDirectory = uncommittedPageFileDirectory;
	}

	public string TransactionHeaderFile { get; private set; }

	public TransactionalFileMappedBuffer[] EnlistedFiles => _enlistedFiles.Values.Select(x => x.Buffer).ToArray();

	public FileTransactionState Status { get; private set; }

	public string UncommittedPageFileDirectory { get; private set; }

	public void Flush() {
		foreach (var file in _enlistedFiles.Values) {
			file.Buffer.Flush();
		}
	}

	public void Commit() {
		// Todo event
		switch (Status) {
			case FileTransactionState.Unchanged:
				break;
			case FileTransactionState.HasChanges:
				ApplyCommit();
				break;
			case FileTransactionState.Committing:
			case FileTransactionState.RollingBack:
				throw new InvalidOperationException("Illegal state");
			default:
				throw new ArgumentOutOfRangeException();
		}
	}

	public void Rollback() {
		// Todo event
		switch (Status) {
			case FileTransactionState.Unchanged:
				break;
			case FileTransactionState.HasChanges:
				ApplyRollback();
				break;
			case FileTransactionState.Committing:
			case FileTransactionState.RollingBack:
				throw new InvalidOperationException("Illegal state");
			default:
				throw new ArgumentOutOfRangeException();
		}
	}

	public TransactionalFileMappedBuffer EnlistFile(string filename, long pageSize, long maxMemory, CacheReapPolicy pageReapPolicy = Sphere10FrameworkDefaults.PageCacheReapPolicy) {
		Guard.ArgumentNotNullOrEmpty(filename, nameof(filename));

		if (File.Exists(filename)) {
			// Normalize filename
			filename = Tools.FileSystem.GetCaseCorrectFilePath(filename);
		}

		using (GloballyEnlistedFiles.EnterWriteScope()) {
			// validate not already enlisted here
			if (_enlistedFiles.ContainsKey(filename))
				throw new InvalidOperationException($"File already enlisted: {filename})");

			// check not globally enlisted
			if (GloballyEnlistedFiles.ContainsKey(filename))
				throw new InvalidOperationException($"File already enlisted in other transaction: {filename})");

			//return EnlistFile(new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(filename, UncommittedPageFileDirectory, pageSize, maxMemory, false), true);
			return EnlistFile(
				new TransactionalFileMappedBuffer(
					TransactionalFileDescriptor.From(filename, UncommittedPageFileDirectory, pageSize, maxMemory, pageReapPolicy),
					FileAccessMode.Append
				),
				true
			);
		}
	}

	public TransactionalFileMappedBuffer EnlistFile(ITransactionalFile transactionalFile, bool ownsFile) {
		TransactionalFileMappedBuffer transactionalBuffer;
		using (GloballyEnlistedFiles.EnterWriteScope()) {
			// validate not already enlisted here
			if (_enlistedFiles.ContainsKey(transactionalFile.FileDescriptor.Path))
				throw new InvalidOperationException($"File already enlisted: {transactionalFile.FileDescriptor.Path})");

			// check not globally enlisted
			if (GloballyEnlistedFiles.ContainsKey(transactionalFile.FileDescriptor.Path))
				throw new InvalidOperationException($"File already enlisted in other transaction: {transactionalFile.FileDescriptor.Path})");

			// Open the file, whose first change records the transaction's changes in its header until the file is delisted. A page deleted without any
			// page written, as when the file is only shortened, is a change too
			transactionalBuffer = transactionalFile.AsBuffer;
			if (transactionalBuffer.RequiresLoad)
				transactionalBuffer.Load();
			EventHandlerEx<object, IPage<byte>> recordChange = (o, page) => {
				if (Status == FileTransactionState.Unchanged) {
					Status = FileTransactionState.HasChanges;
					SaveHeader();
				}
			};
			transactionalBuffer.PageWrite += recordChange;
			transactionalBuffer.PageDeleted += recordChange;

			// Register file
			_enlistedFiles.Add(
				transactionalFile.FileDescriptor.Path,
				new FileDescriptor { Buffer = transactionalBuffer, ShouldDispose = ownsFile, RecordChange = recordChange }
			);
			GloballyEnlistedFiles.Add(transactionalFile.FileDescriptor.Path, transactionalBuffer);
		}
		// Save txn update
		SaveHeader();
		return transactionalBuffer;
	}

	public void DelistFile(string filename) {
		Guard.ArgumentNotNullOrEmpty(filename, nameof(filename));
		Guard.FileExists(filename);
		filename = Tools.FileSystem.GetCaseCorrectFilePath(filename);
		Guard.Argument(_enlistedFiles.ContainsKey(filename), nameof(filename), $"File not enlisted: {filename}");
		DelistFile(_enlistedFiles[filename].Buffer);
	}

	/// <summary>
	/// Stops recording the changes of <paramref name="file"/> and removes it from the transaction, closing it when the transaction opened it. A file closed while
	/// a commit is under way keeps its uncommitted pages for the transaction that resumes the commit.
	/// </summary>
	public void DelistFile(TransactionalFileMappedBuffer file) {
		// The file's changes stop reaching the header before it leaves the transaction
		Guard.ArgumentNotNull(file, nameof(file));
		var enlistedFile = _enlistedFiles[file.FileDescriptor.Path];
		file.PageWrite -= enlistedFile.RecordChange;
		file.PageDeleted -= enlistedFile.RecordChange;
		GloballyEnlistedFiles.Remove(file.FileDescriptor.Path);
		_enlistedFiles.Remove(file.FileDescriptor.Path);
		if (enlistedFile.ShouldDispose) {
			file.RollbackOnDispose = Status is not FileTransactionState.Committing;
			file.Dispose();
		}
	}

	/// <summary>
	/// Delists every file and deletes the header, except the header of a commit or rollback that failed part way through, which the next transaction over the
	/// header finishes.
	/// </summary>
	/// <exception cref="InvalidOperationException">A view is open on a file that the transaction closes. Nothing is delisted.</exception>
	public void Dispose() {
		// A file the transaction closes refuses while a view is open on it, so every such file is checked before any is delisted
		foreach (var file in _enlistedFiles.Values.Where(file => file.ShouldDispose))
			file.Buffer.CheckNoOpenViews();

		// A commit or rollback that failed is finished by the transaction that resumes it from the header
		DelistAll();
		if (Status is not (FileTransactionState.Committing or FileTransactionState.RollingBack))
			File.Delete(TransactionHeaderFile);
	}

	/// <summary>Commits every enlisted file, recording the commit in the header first so that a process that ends partway resumes it.</summary>
	/// <exception cref="InvalidOperationException">A view is open on an enlisted file. Nothing is committed and the state is kept.</exception>
	protected virtual void ApplyCommit() {
		// A file with an open view would refuse its commit after others had committed, so check every file before changing anything
		CheckNoOpenViews();
		// Every file's pages are saved before the header records the commit, so a file that a move changed is whole on disk and a resumed commit
		// finishes it. A buffer's own Committing handler that moves items after this point is not covered
		foreach (var file in _enlistedFiles.Values)
			file.Buffer.SaveMoves();
		Status = FileTransactionState.Committing;
		SaveHeader();
		foreach (var file in _enlistedFiles.Values) {
			file.Buffer.Commit();
		}
		Status = FileTransactionState.Unchanged;
		SaveHeader();
	}

	/// <summary>Rolls back every enlisted file, recording the rollback in the header first so that a process that ends partway resumes it.</summary>
	/// <exception cref="InvalidOperationException">A view is open on an enlisted file. Nothing is rolled back and the state is kept.</exception>
	protected virtual void ApplyRollback() {
		// A file with an open view would refuse its rollback after others had rolled back, so check every file before changing anything
		CheckNoOpenViews();
		Status = FileTransactionState.RollingBack;
		SaveHeader();
		foreach (var file in _enlistedFiles.Values) {
			file.Buffer.Rollback();
		}
		Status = FileTransactionState.Unchanged;
		SaveHeader();
	}

	// Every file is delisted and released, also when closing one of them is refused. The first refusal is thrown afterwards
	private void DelistAll() {
		var exceptions = new List<Exception>();
		foreach (var file in _enlistedFiles.Values.Select(file => file.Buffer).ToArray())
			Tools.Exceptions.ExecuteCapturingException(() => DelistFile(file), exceptions);
		if (exceptions.Count > 0)
			System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exceptions[0]).Throw();
	}

	// Throws while any enlisted file has an open view, which would make that file refuse to commit or roll back
	private void CheckNoOpenViews() {
		foreach (var file in _enlistedFiles.Values)
			file.Buffer.CheckNoOpenViews();
	}

	private void SaveHeader() {
		// Only save header file when there is a change, delete header file when no changes
		if (Status != FileTransactionState.Unchanged) {
			File.WriteAllBytes(TransactionHeaderFile, Tools.Object.SerializeToByteArray(FileTransactionSerializableSurrogate.Dehydrate(this)));
		} else {
			File.Delete(TransactionHeaderFile);
		}
	}

	private void LoadHeader(string transactionHeaderFile) {
		if (!File.Exists(transactionHeaderFile))
			throw new FileNotFoundException("File not found.", transactionHeaderFile);

		var surrogate = Tools.Object.DeserializeFromByteArray(File.ReadAllBytes(transactionHeaderFile)) as FileTransactionSerializableSurrogate;
		this.Status = surrogate.Status;
		this.TransactionHeaderFile = transactionHeaderFile;
		this.UncommittedPageFileDirectory = surrogate.UncomittedPageFileDirectory;
		foreach (var enlistedSurrogate in surrogate.EnlistedFiles) {
			EnlistFile(enlistedSurrogate.Filename, enlistedSurrogate.PageSize, enlistedSurrogate.MaxMemory, enlistedSurrogate.PageReapPolicy);
		}
	}

	private void CheckWritable() {
		switch (Status) {
			case FileTransactionState.Unchanged:
			case FileTransactionState.HasChanges:
				break;
			case FileTransactionState.Committing:
			case FileTransactionState.RollingBack:
			default:
				throw new InvalidOperationException($"Cannot write when file transaction is {Status}");
		}
	}

	public static bool IsEnlisted(string path) {
		Guard.ArgumentNotNull(path, nameof(path));
		Guard.FileExists(path);
		path = Tools.FileSystem.GetCaseCorrectFilePath(path);
		return GloballyEnlistedFiles.ContainsKey(path);
	}

	#region Internal Classes

	private record FileDescriptor {
		public TransactionalFileMappedBuffer Buffer { get; init; }
		public bool ShouldDispose { get; init; }
		public EventHandlerEx<object, IPage<byte>> RecordChange { get; init; }
	}

	#endregion

	#region Serializable Surrogates

	[Serializable]
	public class TransactionalFileSerializableSurrogate {
		public string Filename { get; set; }
		public long PageSize { get; set; }
		public long MaxMemory { get; set; }
		public CacheReapPolicy PageReapPolicy { get; set; } = Sphere10FrameworkDefaults.PageCacheReapPolicy;

		public TransactionalFileSerializableSurrogate() {
		}

		public TransactionalFileSerializableSurrogate(TransactionalFileMappedBuffer file) {
			Dehydrate(file, this);
		}

		public static void Dehydrate(TransactionalFileMappedBuffer @from, TransactionalFileSerializableSurrogate to) {
			to.Filename = from.FileDescriptor.Path;
			to.PageSize = from.PageSize;
			to.MaxMemory = from.MaxMemory;
			to.PageReapPolicy = from.PageReapPolicy;
		}

		public static TransactionalFileSerializableSurrogate Dehydrate(TransactionalFileMappedBuffer transaction) {
			var surrogate = new TransactionalFileSerializableSurrogate();
			Dehydrate(transaction, surrogate);
			return surrogate;
		}

	}


	[Serializable]
	public class FileTransactionSerializableSurrogate {
		public TransactionalFileSerializableSurrogate[] EnlistedFiles { get; set; }
		public FileTransactionState Status { get; set; }
		public string UncomittedPageFileDirectory { get; set; }

		public FileTransactionSerializableSurrogate() {
		}

		public FileTransactionSerializableSurrogate(FileTransaction transaction) {
			Dehydrate(transaction, this);
		}

		public static void Dehydrate(FileTransaction @from, FileTransactionSerializableSurrogate to) {
			to.UncomittedPageFileDirectory = @from.UncommittedPageFileDirectory;
			to.Status = @from.Status;
			to.EnlistedFiles = @from.EnlistedFiles.Select(TransactionalFileSerializableSurrogate.Dehydrate).ToArray();
		}

		public static FileTransactionSerializableSurrogate Dehydrate(FileTransaction transaction) {
			var surrogate = new FileTransactionSerializableSurrogate();
			Dehydrate(transaction, surrogate);
			return surrogate;
		}

	}

	#endregion

}

