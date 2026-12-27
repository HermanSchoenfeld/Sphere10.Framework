// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>
/// A synchronization mechanism similar to the <see cref="Monitor"/> but with "condition-based locking". A producer/consumer queue can use it to
/// synchronize access to a resource. Readers "block until" the collection has items and writers "block until" the collection has free space.
/// <see cref="ProducerBlockUntil"/>, <see cref="ConsumerBlockUntil"/> and <see cref="BlockUntil"/> return a scope that works like a C# "lock"
/// scope except with a condition.
/// </summary>
/// <remarks>
/// lock(obj AND CONDITION) {
///     ... code has exclusive lock on obj and condition is true
/// }
/// A scope takes a permit of its role's semaphore before it enters the monitor, so at most one producer and one consumer hold the monitor or
/// wait on it. Scopes are thread-affine and must be disposed synchronously on the thread that created them.
/// </remarks>
public class ProducerConsumerLock : IDisposable {
	private readonly object _sharedLock;
	private volatile bool _disposed;

	private readonly SemaphoreSlim _producerSemaphore;
	private readonly SemaphoreSlim _consumerSemaphore;

	public ProducerConsumerLock()
		: this(new object()) {
	}

	/// <summary>Creates a lock whose scopes enter the monitor of <paramref name="sharedLock"/>.</summary>
	public ProducerConsumerLock(object sharedLock) {
		// A missing object would fail every scope after it took its permit, so refuse it here
		Guard.ArgumentNotNull(sharedLock, nameof(sharedLock));
		_sharedLock = sharedLock;
		_disposed = false;
		_producerSemaphore = new(1);
		_consumerSemaphore = new(1);
	}

	public object SharedLock => _sharedLock;

	/// <summary>Whether <see cref="Dispose"/> has run, which makes a scope that waits for its condition throw <see cref="ObjectDisposedException"/>.</summary>
	internal bool IsDisposed => _disposed;

	public ProducerConsumerScope ProducerBlockUntil(Func<bool> condition) => BlockUntil(_producerSemaphore, condition);

	public ProducerConsumerScope ConsumerBlockUntil(Func<bool> condition) => BlockUntil(_consumerSemaphore, condition);

	/// <summary>
	/// Returns a scope that takes a permit of <paramref name="semaphore"/> and enters <see cref="SharedLock"/> when created, waiting there until
	/// <paramref name="condition"/> holds, and that releases both when disposed.
	/// </summary>
	public ProducerConsumerScope BlockUntil(SemaphoreSlim semaphore, Func<bool> condition) => new(this, semaphore, condition);

	public void Pulse() {
		lock (_sharedLock)
			Monitor.Pulse(_sharedLock);
	}

	/// <summary>Wakes every scope that waits for its condition or for its permit, and each such construction throws <see cref="ObjectDisposedException"/>.</summary>
	/// <remarks>
	/// The semaphores stay undisposed. A woken scope returns its permit, which wakes the next scope waiting for one, and a scope that holds the
	/// lock returns its permit when it is disposed. Neither semaphore has a wait handle to release, because nothing reads its AvailableWaitHandle.
	/// </remarks>
	public void Dispose() {
		// The first disposal wakes the scopes waiting on the monitor, whose returned permits then wake the scopes waiting for a permit
		if (_disposed)
			return;
		_disposed = true;
		lock (_sharedLock)
			Monitor.PulseAll(_sharedLock);
	}

}

