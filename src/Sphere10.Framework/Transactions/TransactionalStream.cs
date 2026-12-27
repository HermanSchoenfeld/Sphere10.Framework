// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>
/// A stream that can be committed or rolled back.
/// </summary>
public class TransactionalStream<TInnerStream> : StreamDecorator<TInnerStream>, ITransactionalObject where TInnerStream : Stream {
	public event EventHandlerEx Committing { add => _innerTransactionalObject.Committing += value; remove => _innerTransactionalObject.Committing -= value; }
	public event EventHandlerEx Committed { add => _innerTransactionalObject.Committed += value; remove => _innerTransactionalObject.Committed -= value; }
	public event EventHandlerEx RollingBack { add => _innerTransactionalObject.RollingBack += value; remove => _innerTransactionalObject.RollingBack -= value; }
	public event EventHandlerEx RolledBack { add => _innerTransactionalObject.RolledBack += value; remove => _innerTransactionalObject.RolledBack -= value; }

	private readonly ITransactionalObject _innerTransactionalObject;

	public TransactionalStream(TInnerStream innerStream, ITransactionalObject innerTransactionalObject) : base(innerStream)
		=> _innerTransactionalObject = innerTransactionalObject;

	public void Commit() {
		InnerStream.Flush();
		_innerTransactionalObject.Commit();
	}

	public async Task CommitAsync() {
		await InnerStream.FlushAsync();
		await _innerTransactionalObject.CommitAsync();
	}

	public void Rollback() => _innerTransactionalObject.Rollback();

	public Task RollbackAsync() => _innerTransactionalObject.RollbackAsync();
}

/// <inheritdoc />
public class TransactionalStream : TransactionalStream<ExtendedMemoryStream>, ITransactionalFile, ILoadable {
	public event EventHandlerEx<object> Loading { add => InnerStream.Loading += value; remove => InnerStream.Loading -= value; }
	public event EventHandlerEx<object> Loaded { add => InnerStream.Loaded += value; remove => InnerStream.Loaded -= value; }

	private readonly TransactionalFileMappedBuffer _buffer;

	public TransactionalStream(TransactionalFileDescriptor fileDescriptor, FileAccessMode accessMode = FileAccessMode.Default)
		: base(CreateInnerStream(fileDescriptor, accessMode, out var transactionalBuffer), transactionalBuffer) {
		// A rollback reloads the file beneath the stream, so a position past the restored end moves back to it. This handler is
		// subscribed first, so whatever else listens to the rollback sees the position within the file
		_buffer = transactionalBuffer;
		_buffer.RolledBack += () => {
			if (InnerStream.Position > InnerStream.Length)
				InnerStream.Position = InnerStream.Length;
		};
	}

	/// <summary>The order in which the file's page cache evicts pages, from its descriptor.</summary>
	public CacheReapPolicy PageReapPolicy => _buffer.PageReapPolicy;

	/// <summary>The file and the folder where its uncommitted pages wait.</summary>
	public TransactionalFileDescriptor FileDescriptor => _buffer.FileDescriptor;

	/// <summary>The buffer of the file's pages beneath the stream, through which a <see cref="FileTransaction"/> enlists the open file.</summary>
	public TransactionalFileMappedBuffer AsBuffer => _buffer;

	public void Load() => InnerStream.Load();

	public bool RequiresLoad => InnerStream.RequiresLoad;

	public Task LoadAsync(CancellationToken cancellationToken = default) => InnerStream.LoadAsync(cancellationToken);

	private static ExtendedMemoryStream CreateInnerStream(TransactionalFileDescriptor fileDescriptor, FileAccessMode accessMode, out TransactionalFileMappedBuffer transactionalBuffer) {
		transactionalBuffer = new TransactionalFileMappedBuffer(fileDescriptor, accessMode);
		var extendedStream = new ExtendedMemoryStream(transactionalBuffer, true);
		return extendedStream;
	}
}

