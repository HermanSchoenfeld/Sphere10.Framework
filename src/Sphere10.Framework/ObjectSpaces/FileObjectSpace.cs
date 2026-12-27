// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>
/// Object space backed by a transactional file, wiring commit/rollback semantics to the underlying <see cref="TransactionalStream"/>.
/// </summary>
public class FileObjectSpace : ObjectSpace, ITransactionalObject{

	public event EventHandlerEx Committing { add => _fileStream.Committing += value; remove => _fileStream.Committing -= value; }

	public event EventHandlerEx Committed { add => _fileStream.Committed += value; remove => _fileStream.Committed -= value; }

	public event EventHandlerEx RollingBack { add => _fileStream.RollingBack += value; remove => _fileStream.RollingBack -= value; }

	public event EventHandlerEx RolledBack { add => _fileStream.RolledBack += value; remove => _fileStream.RolledBack -= value; }

	private readonly TransactionalStream _fileStream;

	/// <summary>Creates a transactional ObjectSpace with one permanent file-backed container and optional metadata.</summary>
	public FileObjectSpace(Sphere10FrameworkFileDescriptor file, ObjectSpaceDefinition objectSpaceDefinition, SerializerFactory serializerFactory, ComparerFactory comparerFactory, FileAccessMode accessMode = FileAccessMode.Default)
		: this(file, objectSpaceDefinition, serializerFactory, comparerFactory, null, accessMode) {
	}

	/// <summary>
	/// Creates a transactional ObjectSpace whose file and uncommitted pages hold only XTS ciphertext under <paramref name="encryptionKey"/>,
	/// as <see cref="EncryptedTransactionalStream"/> stores them. A null key stores plain bytes. The file's header is read, or written
	/// and committed for a new file, when the space loads, so a key that does not open the file fails the load, here with
	/// <see cref="FileAccessMode.AutoLoad"/> and otherwise at <c>Load()</c>.
	/// </summary>
	public FileObjectSpace(Sphere10FrameworkFileDescriptor file, ObjectSpaceDefinition objectSpaceDefinition, SerializerFactory serializerFactory,
		ComparerFactory comparerFactory, StreamEncryptionKey encryptionKey, FileAccessMode accessMode = FileAccessMode.Default)
		: base(ObjectSpaceStorageHelper.CreateFileStorage(file, objectSpaceDefinition, serializerFactory, comparerFactory, accessMode, encryptionKey, out var fileStream),
			objectSpaceDefinition, serializerFactory, comparerFactory, accessMode, Sphere10FrameworkDefaults.FileObjectSpaceDimensionClusterSize) {
		Guard.ArgumentNotNull(file, nameof(file));
		Guard.ArgumentNotNull(objectSpaceDefinition, nameof(objectSpaceDefinition));
		Guard.ArgumentNotNull(serializerFactory, nameof(serializerFactory));
		Guard.ArgumentNotNull(comparerFactory, nameof(comparerFactory));

		File = file;
		AccessMode = accessMode;

		FlushOnDispose = false; // this flushes on Commiting event, on Dispose we don't want to risk changing the file (Rollback scenario)

		// Create the file stream
		_fileStream = fileStream;
		SubscribeToFileStreamEvents();


		// A load that fails leaves the constructor by its exception, so the caller receives no space to dispose. The file is closed
		// here, because it would otherwise stay open and locked for as long as the process lives.
		if (AccessMode.HasFlag(FileAccessMode.AutoLoad)) {
			try {
				Load();
			} catch {
				Tools.Exceptions.ExecuteIgnoringException(Dispose);
				Tools.Exceptions.ExecuteIgnoringException(_fileStream.Dispose);
				throw;
			}
		}
	}

	public FileAccessMode AccessMode { get; }

	public Sphere10FrameworkFileDescriptor File { get; }

	/// <summary>The order in which the file's page cache evicts pages, as <see cref="ObjectSpaceBuilder.WithPageReapPolicy"/> or <see cref="File"/> selected.</summary>
	public CacheReapPolicy PageReapPolicy => _fileStream.PageReapPolicy;

	public void Commit()  {
		using (EnterAccessScope()) {
			// flush all changed (stored in uncommitted pages)
			_fileStream.Commit();
		}
	}

	public Task CommitAsync() => throw new NotSupportedException();

	public void Rollback() {
		using (EnterAccessScope()) {
			_fileStream.Rollback();
		}
	}

	public Task RollbackAsync() => throw new NotSupportedException();

	/// <summary>Drops what was not committed and closes the file, also when a commit has failed and the space cannot be unloaded any more.</summary>
	public override void Dispose() {
		// The caller learns of the failure, and the file is closed first, because it would otherwise stay open and locked until the space is
		// finalized
		UnsubscribeToFileStreamEvents();
		try {
			base.Dispose();
		} catch {
			Tools.Exceptions.ExecuteIgnoringException(_fileStream.Dispose);
			throw;
		}
	}

	/// <summary>Flushes loaded dimensions before commit while allowing initial transaction recovery.</summary>
	protected virtual void OnCommitting() {
		// Recovery can commit before this ObjectSpace has loaded any dimensions to flush.
		if (!RequiresLoad)
			Flush();
	}

	/// <summary>Lets go of every tracked object after a commit when the space has the <see cref="ObjectSpaceTraits.ReleaseOnCommit"/> trait.</summary>
	protected virtual void OnCommitted() {
		// The flush before the commit stored everything a flush stores, so no instance is needed for what was committed
		if (Traits.HasFlag(ObjectSpaceTraits.ReleaseOnCommit))
			ReleaseTrackedObjects();
	}

	protected virtual void OnRollingBack() => Unload();

	/// <summary>Reloads an initialized container after rollback without reentering initial recovery.</summary>
	protected virtual void OnRolledBack() {
		// Initial transaction recovery already precedes container initialization; avoid reentering that load.
		if (_streams.Initialized) {
			_streams.Initialize();
			Load();
		}
	}

	private void SubscribeToFileStreamEvents() {
		_fileStream.Committing += OnCommitting;
		_fileStream.Committed += OnCommitted;
		_fileStream.RollingBack += OnRollingBack;
		_fileStream.RolledBack += OnRolledBack;
	}

	private void UnsubscribeToFileStreamEvents() {
		if (_fileStream is null)
			return;

		_fileStream.Committing -= OnCommitting;
		_fileStream.Committed -= OnCommitted;
		_fileStream.RollingBack -= OnRollingBack;
		_fileStream.RolledBack -= OnRolledBack;
	}
}


