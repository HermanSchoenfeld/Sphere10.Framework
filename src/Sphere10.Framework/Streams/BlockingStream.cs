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
using System.Threading;

namespace Sphere10.Framework;

public class BlockingStream : Stream {
	private readonly SynchronizedObject _lockForRead;
	private readonly SynchronizedObject _lockForAll;
	private readonly Queue<byte[]> _chunks;
	private byte[] _currentChunk;
	private int _currentChunkPosition;
	private ManualResetEvent _doneWriting;
	private ManualResetEvent _dataAvailable;
	private readonly WaitHandle[] _events;
	private readonly int _doneWritingHandleIndex;
	private bool _illegalToWrite;

	public BlockingStream() {
		_chunks = new Queue<byte[]>();
		_doneWriting = new ManualResetEvent(false);
		_dataAvailable = new ManualResetEvent(false);
		_events = new WaitHandle[] { _dataAvailable, _doneWriting };
		_doneWritingHandleIndex = 1;
		_lockForRead = new SynchronizedObject();
		_lockForAll = new SynchronizedObject();
	}

	public override bool CanRead => true;
	public override bool CanSeek => false;

	public override bool CanWrite {
		get {
			using (_lockForAll.EnterReadScope())
				return !_illegalToWrite;
		}
	}

	public override void Flush() {
	}
	public override long Length => throw new NotSupportedException();

	public override long Position {
		get => throw new NotSupportedException();
		set => throw new NotSupportedException();
	}

	public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
	public override void SetLength(long value) => throw new NotSupportedException();

	public override int Read(byte[] buffer, int offset, int count) {
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		if (offset < 0 || offset >= buffer.Length)
			throw new ArgumentOutOfRangeException(nameof(offset));
		if (count < 0 || offset + count > buffer.Length)
			throw new ArgumentOutOfRangeException(nameof(count));
		ObjectDisposedException.ThrowIf(_dataAvailable == null, this);

		if (count == 0) return 0;

		while (true) {
			// Wait for data or the end of writing. Readers take turns under the read lock, and the queue is shared with the writers.
			var handleIndex = WaitHandle.WaitAny(_events);
			using (_lockForRead.EnterWriteScope()) {
				using (_lockForAll.EnterWriteScope()) {
					if (_currentChunk == null) {
						if (_chunks.Count == 0) {
							if (handleIndex == _doneWritingHandleIndex)
								return 0;
							continue;
						}
						_currentChunk = _chunks.Dequeue();
						_currentChunkPosition = 0;
					}
				}

				var bytesAvailable = _currentChunk.Length - _currentChunkPosition;
				int bytesToCopy;
				if (bytesAvailable > count) {
					bytesToCopy = count;
					System.Buffer.BlockCopy(_currentChunk,
						_currentChunkPosition,
						buffer,
						offset,
						count);
					_currentChunkPosition += count;
				} else {
					bytesToCopy = bytesAvailable;
					System.Buffer.BlockCopy(_currentChunk,
						_currentChunkPosition,
						buffer,
						offset,
						bytesToCopy);
					_currentChunk = null;
					_currentChunkPosition = 0;
					using (_lockForAll.EnterWriteScope())
						if (_chunks.Count == 0)
							_dataAvailable.Reset();
				}
				return bytesToCopy;
			}
		}
	}

	public override void Write(byte[] buffer, int offset, int count) {
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		if (offset < 0 || offset >= buffer.Length)
			throw new ArgumentOutOfRangeException(nameof(offset));
		if (count < 0 || offset + count > buffer.Length)
			throw new ArgumentOutOfRangeException(nameof(count));
		ObjectDisposedException.ThrowIf(_dataAvailable == null, this);

		if (count == 0) return;

		var chunk = new byte[count];
		System.Buffer.BlockCopy(buffer, offset, chunk, 0, count);
		using (_lockForAll.EnterWriteScope()) {
			if (_illegalToWrite)
				throw new InvalidOperationException(
					"Writing has already been completed.");
			_chunks.Enqueue(chunk);
			_dataAvailable.Set();
		}
	}

	public void SetEndOfStream() {
		ObjectDisposedException.ThrowIf(_dataAvailable == null, this);
		using (_lockForAll.EnterWriteScope()) {
			_illegalToWrite = true;
			_doneWriting.Set();
		}
	}

	internal void SetEndOfStreamDueToFailure() {
		try {
			using (_lockForAll.EnterWriteScope()) {
				_illegalToWrite = true;
				_doneWriting.Set();
			}
		} catch {
			// ignored
		}
	}

	public override void Close() {
		base.Close();
		if (_dataAvailable != null) {
			_dataAvailable.Close();
			_dataAvailable = null;
		}
		if (_doneWriting != null) {
			_doneWriting.Close();
			_doneWriting = null;
		}
	}
}

