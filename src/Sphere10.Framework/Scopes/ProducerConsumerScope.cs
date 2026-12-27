// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>
/// Takes a role semaphore permit and a producer-consumer lock's monitor when created, waiting until its condition holds, and releases both
/// when disposed.
/// </summary>
/// <remarks>Keep one concrete owner, normally a using local, and dispose it once on the acquiring thread.</remarks>
public readonly struct ProducerConsumerScope : IScope {
	private readonly object _sharedLock;
	private readonly SemaphoreSlim _semaphore;
	private readonly int _threadId;

	/// <summary>
	/// Takes a permit of <paramref name="semaphore"/> and enters the shared lock of <paramref name="owner"/>, waiting on that lock until
	/// <paramref name="condition"/> holds.
	/// </summary>
	/// <remarks>
	/// The condition runs under the shared lock. While it is false the constructor pulses the lock and waits on it, so another waiter can check
	/// its own condition. If the condition throws, or the owner is disposed, the constructor leaves the lock and returns the permit before the
	/// exception propagates. Disposing the owner wakes a constructor that waits on the lock, and the permit it returns wakes the next constructor
	/// waiting for one, so every waiting constructor throws <see cref="ObjectDisposedException"/>.
	/// </remarks>
	internal ProducerConsumerScope(ProducerConsumerLock owner, SemaphoreSlim semaphore, Func<bool> condition) {
		// The guards run before the wait, so a rejected call takes nothing
		Guard.ArgumentNotNull(owner, nameof(owner));
		Guard.ArgumentNotNull(semaphore, nameof(semaphore));
		Guard.ArgumentNotNull(condition, nameof(condition));
		_sharedLock = owner.SharedLock;
		_semaphore = semaphore;
		_threadId = Thread.CurrentThread.ManagedThreadId;

		// Take the permit, then the monitor, and wait on the monitor until the condition holds, unwinding both on failure
		//Tools.Debugger.AddMessage($"TID:{_threadId} waiting");
		semaphore.Wait(); // note: if MANY more threads than cores start piling up here, this can become very slow!
		//Tools.Debugger.AddMessage($"TID:{_threadId} entered");
		try {
			Monitor.Enter(_sharedLock);
			while (!condition() || owner.IsDisposed) {
				ObjectDisposedException.ThrowIf(owner.IsDisposed, owner);
				Monitor.Pulse(_sharedLock);
				Monitor.Wait(_sharedLock);
				Debug.Assert(Thread.CurrentThread.ManagedThreadId == _threadId, "Different thread in lock loop, can lead to forever locks");
			}
		} catch {
			if (Monitor.IsEntered(_sharedLock)) {
				Monitor.Pulse(_sharedLock);
				Monitor.Exit(_sharedLock);
			}
			semaphore.Release();
			throw;
		}
	}

	public void Dispose() {
		Debug.Assert(Thread.CurrentThread.ManagedThreadId == _threadId, "Different thread terminating access scope, can lead to forever locks");
		Monitor.Pulse(_sharedLock); // This is needed since other call queues may be connected with _lock, waiting for whatever this operation does
		Monitor.Exit(_sharedLock);
		_semaphore.Release();
		//Tools.Debugger.AddMessage($"TID:{_threadId} exited");
	}

	public ValueTask DisposeAsync() => ValueTask.FromException(new NotSupportedException("Thread-affine lock scopes require synchronous disposal."));
}
