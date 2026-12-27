// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>
/// This class can be used to enqueue items from multiple threads for processing one at a time, in arrival sequence. For example,
/// incoming messages from many threads can be processed in the order they arrived using this class without any blocking on the enqueue.
/// </summary>
/// <remarks>
/// A processor is either synchronous or asynchronous. An asynchronous processor is awaited, so the queue holds no thread while an item's
/// processing is pending, and the next item starts only once that processing has completed. A synchronous processor runs on a thread-pool
/// thread, which a processor that blocks holds until it returns.
///
/// Consider <see cref="SerialThreadPool"/> for new action-based queues. This queue retains buffered
/// batch processing and per-item success, failure, and error notifications.
/// </remarks>
/// <typeparam name="T"></typeparam>
public class ProcessingQueue<T> {
	public const int DefaultMaxMessages = 1000000;
	public EventHandlerEx<T> Succeeded;
	public EventHandlerEx<T> Failed;
	public EventHandlerEx<T, Exception> Errors;

	private readonly SynchronizedQueue<T> _queue;
	private readonly Func<T, ValueTask<Result>> _processor;
	private readonly int _maxMessages;
	private Task _drain; // the processing of the queued items while it runs, guarded by the queue's write scope
	private bool _enabled;

	public ProcessingQueue(Action<T> processor, int maxMessages = DefaultMaxMessages)
		: this(new SynchronizedQueue<T>(), processor, maxMessages) {
	}

	public ProcessingQueue(SynchronizedQueue<T> queue, Action<T> processor, int maxMessages = DefaultMaxMessages)
		: this((item) => {
				processor(item);
				return new ValueTask<Result>(Result.Success);
			},
			queue,
			maxMessages) {
	}

	public ProcessingQueue(Func<T, bool> processor, int maxMessages = DefaultMaxMessages)
		: this(new SynchronizedQueue<T>(), processor, maxMessages) {
	}

	public ProcessingQueue(SynchronizedQueue<T> queue, Func<T, bool> processor, int maxMessages = DefaultMaxMessages)
		: this((item) => new ValueTask<Result>(ToResult(item, processor(item))), queue, maxMessages) {
	}

	public ProcessingQueue(Func<T, Result> processor, int maxMessages = DefaultMaxMessages)
		: this(new SynchronizedQueue<T>(), processor, maxMessages) {
	}

	public ProcessingQueue(SynchronizedQueue<T> queue, Func<T, Result> processor, int maxMessages = DefaultMaxMessages)
		: this((item) => new ValueTask<Result>(processor(item)), queue, maxMessages) {
	}

	/// <summary>Creates a queue whose asynchronous <paramref name="processor"/> is awaited for each item.</summary>
	public ProcessingQueue(Func<T, Task> processor, int maxMessages = DefaultMaxMessages)
		: this(new SynchronizedQueue<T>(), processor, maxMessages) {
	}

	/// <summary>Creates a queue over <paramref name="queue"/> whose asynchronous <paramref name="processor"/> is awaited for each item.</summary>
	public ProcessingQueue(SynchronizedQueue<T> queue, Func<T, Task> processor, int maxMessages = DefaultMaxMessages)
		: this(async (item) => {
				await processor(item).ConfigureAwait(false);
				return Result.Success;
			},
			queue,
			maxMessages) {
	}

	/// <summary>Creates a queue whose asynchronous <paramref name="processor"/> is awaited for each item and reports whether it succeeded.</summary>
	public ProcessingQueue(Func<T, Task<bool>> processor, int maxMessages = DefaultMaxMessages)
		: this(new SynchronizedQueue<T>(), processor, maxMessages) {
	}

	/// <summary>
	/// Creates a queue over <paramref name="queue"/> whose asynchronous <paramref name="processor"/> is awaited for each item and reports whether
	/// it succeeded.
	/// </summary>
	public ProcessingQueue(SynchronizedQueue<T> queue, Func<T, Task<bool>> processor, int maxMessages = DefaultMaxMessages)
		: this(async (item) => ToResult(item, await processor(item).ConfigureAwait(false)), queue, maxMessages) {
	}

	/// <summary>Creates a queue whose asynchronous <paramref name="processor"/> is awaited for each item and returns its result.</summary>
	public ProcessingQueue(Func<T, Task<Result>> processor, int maxMessages = DefaultMaxMessages)
		: this(new SynchronizedQueue<T>(), processor, maxMessages) {
	}

	/// <summary>
	/// Creates a queue over <paramref name="queue"/> whose asynchronous <paramref name="processor"/> is awaited for each item and returns its result.
	/// </summary>
	public ProcessingQueue(SynchronizedQueue<T> queue, Func<T, Task<Result>> processor, int maxMessages = DefaultMaxMessages)
		: this((item) => new ValueTask<Result>(processor(item)), queue, maxMessages) {
	}

	// Every constructor ends here. A synchronous processor arrives as a completed result, which the drain awaits without leaving its thread.
	private ProcessingQueue(Func<T, ValueTask<Result>> processor, SynchronizedQueue<T> queue, int maxMessages) {
		_queue = queue;
		_processor = processor;
		_maxMessages = maxMessages;
		_enabled = false;
		_drain = null;
	}

	public bool Enabled {
		get => _enabled;
		set {
			if (_enabled == value)
				return;

			using (_queue.EnterWriteScope()) {
				_enabled = value;
				StartProcessing();
			}
		}
	}

	public void Enqueue(T item) {
		using (_queue.EnterWriteScope()) {
			if (_queue.Count > _maxMessages)
				throw new InvalidOperationException("Queue full");
			_queue.Add(item);
			if (_enabled)
				StartProcessing();
		}
	}

	private static Result ToResult(T item, bool succeeded)
		=> succeeded ? Result.Success : Result.Error($"Failed to process item: {item?.ToString() ?? "<null>"}");

	private void StartProcessing() {
		Guard.Ensure(_enabled == true);
		using (_queue.EnterWriteScope()) {
			if (_drain is not null)
				return;
			// The drain starts on a worker, so no processor runs on the thread that enqueued its item
			if (_queue.Count > 0)
				_drain = Task.Run(ProcessQueueAsync);
		}
	}

	private async Task ProcessQueueAsync() {
		while (true) {
			// Gather items in list for processing outside the lock scope. The drain ends under the same scope as an enqueue starts one,
			// so an item that arrives as it ends is never left behind.
			var toProcess = new Queue<T>();
			using (_queue.EnterWriteScope()) {
				if (!_queue.Any()) {
					_drain = null;
					return;
				}
				foreach (var item in _queue)
					toProcess.Enqueue(item);
				_queue.Clear();
			}

			// Items are processed sequentially without locking queue, and no thread is held while an asynchronous processor is pending
			foreach (var item in toProcess) {
				try {
					var result = await _processor(item).ConfigureAwait(false);
					if (result.IsSuccess)
						Succeeded?.InvokeAsync(item);
					else
						Failed?.InvokeAsync(item);
				} catch (Exception error) {
					Errors?.InvokeAsync(item, error);
				}
			}
		}
	}
}
