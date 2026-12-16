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

public class BackgroundOutputStream : Stream {
	private readonly SynchronizedObject _lock = new();
	private readonly Queue<byte[]> _writeQueue = new Queue<byte[]>();
	private readonly EventWaitHandle _idleEvent = new EventWaitHandle(true, EventResetMode.ManualReset);
	private bool _writing;
	private Exception _lastException;
	private bool _disposed;

	private readonly Stream _underlyingStream;
	private readonly Action _underlyingFlushAction;

	public BackgroundOutputStream(Stream underlyingStream, Action underlyingFlushAction) {
		_underlyingStream = underlyingStream;
		_underlyingFlushAction = underlyingFlushAction;
	}

	/// <summary>The failure of the background writer, which every later call throws, or null.</summary>
	private Exception LastException {
		get {
			using (_lock.EnterReadScope())
				return _lastException;
		}
	}

	public override void Flush() {
		if (LastException is { } failure)
			throw failure;

		if (!_idleEvent.WaitOne(1000 * 3600 * 4)) // 4 hours
			throw LastException
			      ?? new IOException("BackgroundOutputStream timed out.");

		if (LastException is { } lateFailure)
			throw lateFailure;
	}

	protected override void Dispose(bool disposing) {
		if (!_disposed) {
			if (disposing) {
				Flush();
			}
			_disposed = true;
		}
		base.Dispose(disposing);
	}

	public override void Write(byte[] buffer, int offset, int count) {
		if (LastException is { } failure)
			throw failure;

		if (count < 0)
			throw new ArgumentOutOfRangeException("count", count, "Count is negative.");
		if (0 == count)
			return;

		byte[] localBuffer = new byte[count];
		System.Array.Copy(buffer, offset, localBuffer, 0, count);

		// The queue, the writing flag and the idle event change together, so a flush never sees an idle stream with writes queued
		var startsWriter = false;
		using (_lock.EnterWriteScope()) {
			_idleEvent.Reset();
			_writeQueue.Enqueue(localBuffer);
			if (!_writing) {
				_writing = true;
				startsWriter = true;
			}
		}
		if (startsWriter)
			ThreadPool.QueueUserWorkItem(BackgroundWrite);
	}

	private void BackgroundWrite(object nothing) {
		try {
			while (true) {
				// Take the next buffer, or become idle when there is none
				byte[] localBuffer;
				using (_lock.EnterWriteScope()) {
					if (_writeQueue.Count < 1) {
						_writing = false;
						_idleEvent.Set();
						return;
					}
					localBuffer = _writeQueue.Dequeue();
				}

				// Write it outside the scope, so that callers can queue more meanwhile
				_underlyingStream.Write(localBuffer, 0, localBuffer.Length);
				_underlyingFlushAction.Invoke();
			}
		} catch (Exception ee) {
			using (_lock.EnterWriteScope())
				_lastException = ee;
		}
	}

	public override bool CanWrite {
		get { return true; }
	}

	#region Unsupported operations

	public override bool CanRead {
		get { return false; }
	}

	public override long Seek(long offset, SeekOrigin origin) {
		throw new NotSupportedException();
	}

	public override bool CanSeek {
		get { return false; }
	}

	public override void SetLength(long value) {
		throw new NotSupportedException();
	}

	public override int Read(byte[] buffer, int offset, int count) {
		throw new NotSupportedException();
	}

	public override long Length {
		get { throw new NotSupportedException(); }
	}

	public override long Position {
		get { throw new NotSupportedException(); }
		set { throw new NotSupportedException(); }
	}

	#endregion

}

