// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>
/// An awaitable signal that wakes one waiter for each <see cref="Set"/>, in the order they began to wait. A signal that finds nobody waiting is
/// kept until the next wait, and signals kept that way count as one.
/// </summary>
/// <remarks>
/// A waiter occupies no thread. The state is guarded by short write scopes, so the signal may be set and awaited from any thread. A wait that
/// times out or is cancelled takes no signal with it.
/// </remarks>
public sealed class AsyncAutoResetEvent : SynchronizedObject {
	private readonly LinkedList<TaskCompletionSource<bool>> _waiters = new();
	private bool _isSet;

	/// <summary>Wakes the waiter that has waited longest, or keeps the signal for the next wait when nobody waits.</summary>
	public void Set() {
		// A waiter whose time is up or that was cancelled has left the list, or is about to and is passed over
		using var scope = EnterWriteScope();
		while (_waiters.First is { } first) {
			_waiters.RemoveFirst();
			if (first.Value.TrySetResult(true))
				return;
		}
		_isSet = true;
	}

	/// <summary>Waits until the signal is set. A signal that was kept is taken at once.</summary>
	public Task WaitAsync(CancellationToken cancellationToken = default)
		=> WaitAsync(Timeout.InfiniteTimeSpan, cancellationToken);

	/// <summary>Waits until the signal is set or the time is up. A signal that was kept is taken at once.</summary>
	/// <param name="timeout">How long to wait, or <see cref="Timeout.InfiniteTimeSpan"/>.</param>
	/// <param name="cancellationToken">Ends the wait with an <see cref="OperationCanceledException"/>.</param>
	/// <returns>True when the signal was taken, false when the time was up first.</returns>
	public async Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken = default) {
		// A kept signal is taken without waiting
		cancellationToken.ThrowIfCancellationRequested();
		var waiter = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		LinkedListNode<TaskCompletionSource<bool>> node;
		using (EnterWriteScope()) {
			if (_isSet) {
				_isSet = false;
				return true;
			}
			if (timeout == TimeSpan.Zero)
				return false;
			node = _waiters.AddLast(waiter);
		}

		// The time and the cancellation end the wait unless a signal came first, and a wait they end leaves the list at once
		using var timer = new CancellationTokenSource();
		if (timeout != Timeout.InfiniteTimeSpan)
			timer.CancelAfter(timeout);
		using var timeUp = timer.Token.Register(() => Leave(node, () => waiter.TrySetResult(false)));
		using var cancelled = cancellationToken.Register(() => Leave(node, () => waiter.TrySetCanceled(cancellationToken)));
		return await waiter.Task.ConfigureAwait(false);
	}

	// Ends a wait that no signal has reached and takes it out of the list. A wait that a signal reached first is left as it is.
	private void Leave(LinkedListNode<TaskCompletionSource<bool>> node, Func<bool> end) {
		using var scope = EnterWriteScope();
		if (end() && node.List != null)
			_waiters.Remove(node);
	}
}
