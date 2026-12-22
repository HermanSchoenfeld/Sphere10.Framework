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
/// A synchronization mechanism similar to the <see cref="Monitor"/> but with "condition-based locking". This can be used by a producer/consumer queue to synchronize
/// access to resource. Readers "block until" the collection has items and writers "block until" the collection has free space.
///
/// The constructs are provided by <see cref="BlockUntil"/> and <see cref="DelayUntil"/> which return a scope that functions conceptually similar to a C# "lock" scope except
/// with a condition.
///
/// 
/// </summary>
/// <remarks>
/// lock(obj AND CONDITION) { 
///     ... code has exclusive lock on obj and condition is true
/// }
/// The delay helpers acquire the thread-affine monitor inside Task.Run; they do not marshal disposal back to that worker.
/// Returned scopes require synchronous disposal on the acquiring thread.
/// </remarks>
public class ProducerConsumerLock : IDisposable {
	private readonly object _sharedLock;
	private volatile bool _disposed;

	private readonly SemaphoreSlim _producerSemaphore;
	private readonly SemaphoreSlim _consumerSemaphore;

	public ProducerConsumerLock()
		: this(new object()) {
	}

	public ProducerConsumerLock(object sharedLock) {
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

	public void Dispose() {
		if (_disposed)
			return;
		_disposed = true;
		lock (_sharedLock)
			Monitor.PulseAll(_sharedLock);
		Tools.Exceptions.ExecuteIgnoringException(_producerSemaphore.Dispose);
		Tools.Exceptions.ExecuteIgnoringException(_consumerSemaphore.Dispose);
	}

}

