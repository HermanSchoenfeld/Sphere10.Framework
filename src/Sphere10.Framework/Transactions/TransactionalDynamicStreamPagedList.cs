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
/// A list of variably sized items stored in contiguous pages of a file, whose changes persist only when committed. It is a <see cref="StreamPagedList{TItem}"/> of
/// <see cref="StreamPagedListType.Dynamic"/> pages over a <see cref="TransactionalStream"/>, so items are added and removed at the end and uncommitted pages wait
/// beside the file.
/// </summary>
/// <remarks>
/// A rollback reverts the file and the list reads its pages again before the <see cref="RolledBack"/> handlers run. Disposing a list that owns its file rolls back
/// whatever was not committed.
/// </remarks>
/// <typeparam name="TItem">Type of item</typeparam>
public class TransactionalDynamicStreamPagedList<TItem> : StreamPagedList<TItem>, ITransactionalObject, IDisposable {
	public event EventHandlerEx Committing { add => _transactionalStream.Committing += value; remove => _transactionalStream.Committing -= value; }
	public event EventHandlerEx Committed { add => _transactionalStream.Committed += value; remove => _transactionalStream.Committed -= value; }
	public event EventHandlerEx RollingBack { add => _transactionalStream.RollingBack += value; remove => _transactionalStream.RollingBack -= value; }
	public event EventHandlerEx RolledBack { add => _transactionalStream.RolledBack += value; remove => _transactionalStream.RolledBack -= value; }

	private readonly TransactionalStream _transactionalStream;

	/// <summary>Opens the list stored in the file <paramref name="fileDescriptor"/> names, holding at most <paramref name="pageSize"/> items per page.</summary>
	/// <remarks>The file closes with the list, and with a list that fails to load.</remarks>
	public TransactionalDynamicStreamPagedList(
		Sphere10FrameworkFileDescriptor fileDescriptor,
		IItemSerializer<TItem> serializer,
		long pageSize,
		FileAccessMode accessMode = FileAccessMode.Default
	) : this(new TransactionalStream(fileDescriptor, accessMode.WithoutAutoLoad()), serializer, pageSize, fileDescriptor.Endianness) {
		// The list loads once it owns the file, so a load that fails closes the file, since a constructor that throws leaves no list to dispose
		OwnsStream = true;
		if (accessMode.HasFlag(FileAccessMode.AutoLoad) && RequiresLoad) {
			try {
				Load();
			} catch {
				_transactionalStream.RolledBack -= ReloadPages;
				_transactionalStream.Dispose();
				throw;
			}
		}
	}

	/// <summary>Opens the list stored in <paramref name="transactionalStream"/>, holding at most <paramref name="pageSize"/> items per page.</summary>
	/// <remarks>The stream stays open for its owner unless <see cref="OwnsStream"/> is set.</remarks>
	public TransactionalDynamicStreamPagedList(
		TransactionalStream transactionalStream,
		IItemSerializer<TItem> serializer,
		long pageSize,
		Endianness endianness = Sphere10FrameworkDefaults.Endianness,
		bool autoLoad = false
	) : base(StreamPagedListType.Dynamic, serializer, transactionalStream, pageSize, endianness) {
		// A rollback reverts the stream, so the pages are read again before anyone else hears of it, and a list that fails to load stops following the stream
		_transactionalStream = transactionalStream;
		_transactionalStream.RolledBack += ReloadPages;
		if (autoLoad && RequiresLoad) {
			try {
				Load();
			} catch {
				_transactionalStream.RolledBack -= ReloadPages;
				throw;
			}
		}
	}

	/// <summary>Whether disposing the list closes its stream.</summary>
	public bool OwnsStream { get; set; }

	/// <summary>Writes the uncommitted pages into the file.</summary>
	public virtual void Commit() => _transactionalStream.Commit();

	/// <summary>Writes the uncommitted pages into the file.</summary>
	public virtual Task CommitAsync() => _transactionalStream.CommitAsync();

	/// <summary>Discards the uncommitted pages and reads the committed ones again.</summary>
	public virtual void Rollback() => _transactionalStream.Rollback();

	/// <summary>Discards the uncommitted pages and reads the committed ones again.</summary>
	public virtual Task RollbackAsync() => _transactionalStream.RollbackAsync();

	/// <summary>Closes the stream when the list owns it, which rolls back whatever was not committed.</summary>
	public virtual void Dispose() {
		// The list stops following the stream first, since closing the file rolls back
		_transactionalStream.RolledBack -= ReloadPages;
		if (OwnsStream)
			_transactionalStream.Dispose();
	}

	// Reads the pages of the reverted stream
	private void ReloadPages() {
		RequiresLoad = true;
		Load();
	}
}
