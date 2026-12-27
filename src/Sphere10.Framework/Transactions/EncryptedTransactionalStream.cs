// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>A transactional file whose bytes are encrypted in XTS mode, behind a plain header that names the key.</summary>
/// <remarks>
/// <para>
/// The encryption sits above the transactional layer, so the committed file and its uncommitted pages hold only ciphertext, and commit
/// and rollback stay atomic. A transactional file rewrites bytes in place, which XTS permits and CTR would expose, so the mode is always
/// <see cref="StreamEncryptionMode.XTS"/>. The encrypted stream keeps no bytes of its own, so committing and rolling back need nothing
/// beyond the file's.
/// </para>
/// <para>
/// The header is read when the stream loads, and an empty file's header is written and committed then, so rolling back what follows
/// keeps it. A wrong key fails the load. The constructor over a file descriptor loads at once when its access mode includes
/// <see cref="FileAccessMode.AutoLoad"/>, and the constructor over a transactional file leaves the load to <see cref="Load"/>, which a
/// clustered container above the stream calls before its first read. Until the stream loads, its length, position and bytes throw.
/// </para>
/// <para>Not thread-safe.</para>
/// </remarks>
public class EncryptedTransactionalStream : Stream, ITransactionalObject, ILoadable {
	/// <inheritdoc />
	public event EventHandlerEx Committing { add => _file.Committing += value; remove => _file.Committing -= value; }

	/// <inheritdoc />
	public event EventHandlerEx Committed { add => _file.Committed += value; remove => _file.Committed -= value; }

	/// <inheritdoc />
	public event EventHandlerEx RollingBack { add => _file.RollingBack += value; remove => _file.RollingBack -= value; }

	/// <inheritdoc />
	public event EventHandlerEx RolledBack { add => _file.RolledBack += value; remove => _file.RolledBack -= value; }

	/// <inheritdoc />
	public event EventHandlerEx<object> Loading;

	/// <inheritdoc />
	public event EventHandlerEx<object> Loaded;

	private readonly TransactionalStream _file;
	private readonly StreamEncryptionKey _key;
	private readonly bool _ownsFile;
	private EncryptedStorageStream _storage;
	private bool _closed;

	/// <summary>Opens or creates an encrypted transactional file.</summary>
	/// <param name="fileDescriptor">The file and its pages.</param>
	/// <param name="key">The key the file is encrypted with.</param>
	/// <param name="accessMode">How the file is opened. With <see cref="FileAccessMode.AutoLoad"/> the stream loads here.</param>
	/// <exception cref="System.Security.Cryptography.CryptographicException">
	/// The stream loads here and the key does not open the file. The file is closed again.
	/// </exception>
	public EncryptedTransactionalStream(TransactionalFileDescriptor fileDescriptor, StreamEncryptionKey key, FileAccessMode accessMode = FileAccessMode.Default) {
		// The file opens only with a key to read it
		Guard.ArgumentNotNull(fileDescriptor, nameof(fileDescriptor));
		Guard.ArgumentNotNull(key, nameof(key));
		_file = new TransactionalStream(fileDescriptor, accessMode.WithoutAutoLoad());
		_key = key;
		_ownsFile = true;

		// A load that fails leaves the constructor by its exception, so the caller receives no stream to dispose, and the file closes here
		if (accessMode.HasFlag(FileAccessMode.AutoLoad)) {
			try {
				Load();
			} catch {
				Tools.Exceptions.ExecuteIgnoringException(Dispose);
				throw;
			}
		}
	}

	/// <summary>
	/// Encrypts the bytes of a transactional file, behind the header it begins with or a new one when it is empty. Nothing is read until the
	/// stream loads.
	/// </summary>
	/// <param name="file">The file.</param>
	/// <param name="key">The key the file is encrypted with.</param>
	/// <param name="leaveOpen">Whether disposal leaves the file open.</param>
	public EncryptedTransactionalStream(TransactionalStream file, StreamEncryptionKey key, bool leaveOpen = false) {
		Guard.ArgumentNotNull(file, nameof(file));
		Guard.ArgumentNotNull(key, nameof(key));
		_file = file;
		_key = key;
		_ownsFile = !leaveOpen;
	}

	/// <summary>Whether the header has yet to be read. The file beneath reloads itself when it commits or rolls back.</summary>
	public bool RequiresLoad => _storage is null;

	/// <inheritdoc />
	public override bool CanRead => _storage?.CanRead ?? (!_closed && _file.CanRead);

	/// <inheritdoc />
	public override bool CanSeek => _storage?.CanSeek ?? (!_closed && _file.CanSeek);

	/// <inheritdoc />
	public override bool CanWrite => _storage?.CanWrite ?? (!_closed && _file.CanWrite);

	/// <inheritdoc />
	public override long Length => Storage.Length;

	/// <inheritdoc />
	public override long Position {
		get => Storage.Position;
		set => Storage.Position = value;
	}

	// The encrypted bytes, which exist once the header is read
	private EncryptedStorageStream Storage => _storage ?? throw new InvalidOperationException("The encrypted stream is not loaded.");

	/// <summary>Reads the header, or writes and commits one for an empty file, and loads the file first when it needs loading.</summary>
	/// <exception cref="System.Security.Cryptography.CryptographicException">The key does not open the file, or its header was changed.</exception>
	public void Load() {
		// A loaded stream reads nothing again
		if (!RequiresLoad)
			return;
		Loading?.Invoke(this);
		_storage = OpenStorage();
		Loaded?.Invoke(this);
	}

	/// <summary>Loads the file's pages asynchronously, then reads or writes the header as <see cref="Load"/> does.</summary>
	public async Task LoadAsync(CancellationToken cancellationToken = default) {
		// The header is one small read once the pages are loaded
		if (!RequiresLoad)
			return;
		Loading?.Invoke(this);
		if (_file.RequiresLoad)
			await _file.LoadAsync(cancellationToken);
		_storage = OpenStorage();
		Loaded?.Invoke(this);
	}

	/// <inheritdoc />
	public void Commit() {
		// Whatever the encrypted stream holds reaches the file before the file commits
		_storage?.Flush();
		_file.Commit();
	}

	/// <inheritdoc />
	public async Task CommitAsync() {
		// As Commit, without blocking
		if (_storage is not null)
			await _storage.FlushAsync();
		await _file.CommitAsync();
	}

	/// <inheritdoc />
	public void Rollback() => _file.Rollback();

	/// <inheritdoc />
	public Task RollbackAsync() => _file.RollbackAsync();

	/// <inheritdoc />
	public override void Flush() => _storage?.Flush();

	/// <inheritdoc />
	public override Task FlushAsync(CancellationToken cancellationToken) => _storage?.FlushAsync(cancellationToken) ?? Task.CompletedTask;

	/// <inheritdoc />
	public override long Seek(long offset, SeekOrigin origin) => Storage.Seek(offset, origin);

	/// <inheritdoc />
	public override void SetLength(long value) => Storage.SetLength(value);

	/// <inheritdoc />
	public override int Read(byte[] buffer, int offset, int count) => Storage.Read(buffer, offset, count);

	/// <inheritdoc />
	public override int Read(Span<byte> buffer) => Storage.Read(buffer);

	/// <inheritdoc />
	public override int ReadByte() => Storage.ReadByte();

	/// <inheritdoc />
	public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		=> Storage.ReadAsync(buffer, offset, count, cancellationToken);

	/// <inheritdoc />
	public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => Storage.ReadAsync(buffer, cancellationToken);

	/// <inheritdoc />
	public override void Write(byte[] buffer, int offset, int count) => Storage.Write(buffer, offset, count);

	/// <inheritdoc />
	public override void Write(ReadOnlySpan<byte> buffer) => Storage.Write(buffer);

	/// <inheritdoc />
	public override void WriteByte(byte value) => Storage.WriteByte(value);

	/// <inheritdoc />
	public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		=> Storage.WriteAsync(buffer, offset, count, cancellationToken);

	/// <inheritdoc />
	public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) => Storage.WriteAsync(buffer, cancellationToken);

	/// <inheritdoc />
	public override void Close() {
		// The file closes first, while the encrypted bytes still read, because closing it rolls back what remains uncommitted and whatever
		// listens to the rollback reads them again
		if (_closed)
			return;
		_closed = true;
		if (_ownsFile)
			_file.Dispose();
		_storage?.Close();
		base.Close();
	}

	/// <summary>
	/// Returns what <paramref name="create"/> builds over this file, and closes the file when it throws. A collection's constructor hands what
	/// it builds to its base constructor, where it cannot catch, and nothing else would close the file.
	/// </summary>
	internal T CreateOrClose<T>(Func<T> create) {
		try {
			return create();
		} catch {
			Tools.Exceptions.ExecuteIgnoringException(Dispose);
			throw;
		}
	}

	// Reads the header, or writes one to an empty file and commits it, so that a rollback before the first commit keeps it
	private EncryptedStorageStream OpenStorage() {
		ObjectDisposedException.ThrowIf(_closed, this);
		var storage = new EncryptedStorageStream(_file, _key, StreamEncryptionMode.XTS, leaveOpen: true);
		if (storage.IsNew) {
			try {
				_file.Commit();
			} catch {
				storage.Dispose();
				throw;
			}
		}
		return storage;
	}
}
