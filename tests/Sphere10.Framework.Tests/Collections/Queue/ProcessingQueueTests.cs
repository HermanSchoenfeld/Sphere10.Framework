// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Tests the order, the notifications and the thread use of <see cref="ProcessingQueue{T}"/> with synchronous and asynchronous processors.</summary>
[TestFixture]
[NonParallelizable] // The count of busy thread-pool threads belongs to the whole process
public class ProcessingQueueTests {
	private const int WaitMS = 10000;
	private const int PollMS = 10;

	/// <summary>Items wait until the queue is enabled and are then processed in the order they arrived.</summary>
	[Test]
	public void ItemsWaitForTheQueueToBeEnabledAndKeepTheirOrder() {
		// Items queued before and after the queue is enabled
		const int itemCount = 200;
		var processed = new SynchronizedList<int>();
		var queue = new ProcessingQueue<int>(item => processed.Add(item));
		for (var item = 0; item < itemCount / 2; item++)
			queue.Enqueue(item);
		Assert.That(processed, Is.Empty);
		queue.Enabled = true;
		for (var item = itemCount / 2; item < itemCount; item++)
			queue.Enqueue(item);

		// Every item was processed, in arrival order
		Assert.That(() => processed.Count, Is.EqualTo(itemCount).After(WaitMS, PollMS));
		Assert.That(processed, Is.EqualTo(Enumerable.Range(0, itemCount)));
	}

	/// <summary>A processor that reports failure raises <c>Failed</c> for its item, and one that reports success raises <c>Succeeded</c>.</summary>
	[Test]
	public void ProcessorThatReportsFailureRaisesFailed() {
		// Odd items fail
		var succeeded = new SynchronizedList<int>();
		var failed = new SynchronizedList<int>();
		var queue = new ProcessingQueue<int>(item => item % 2 == 0) { Enabled = true };
		queue.Succeeded += item => succeeded.Add(item);
		queue.Failed += item => failed.Add(item);
		for (var item = 0; item < 10; item++)
			queue.Enqueue(item);

		// Each item raised the notification of its outcome
		Assert.That(() => succeeded.Count + failed.Count, Is.EqualTo(10).After(WaitMS, PollMS));
		Assert.That(succeeded, Is.EquivalentTo(new[] { 0, 2, 4, 6, 8 }));
		Assert.That(failed, Is.EquivalentTo(new[] { 1, 3, 5, 7, 9 }));
	}

	/// <summary>A processor that throws is reported through <c>Errors</c> with its item, and the items behind it are still processed.</summary>
	[Test]
	public void ProcessorThatThrowsIsReportedAndTheQueueContinues() {
		// The third item throws
		var processed = new SynchronizedList<int>();
		var errors = new SynchronizedList<(int Item, Exception Error)>();
		var queue = new ProcessingQueue<int>(item => {
			Guard.Ensure(item != 2, "Expected processing failure");
			processed.Add(item);
		}) { Enabled = true };
		queue.Errors += (item, error) => errors.Add((item, error));
		for (var item = 0; item < 5; item++)
			queue.Enqueue(item);

		// The other four were processed in order, and the error names the item that threw
		Assert.That(() => processed.Count + errors.Count, Is.EqualTo(5).After(WaitMS, PollMS));
		Assert.That(processed, Is.EqualTo(new[] { 0, 1, 3, 4 }));
		Assert.That(errors.Single().Item, Is.EqualTo(2));
		Assert.That(errors.Single().Error, Is.TypeOf<InvalidOperationException>());
	}

	/// <summary>An item that arrives just as the queue finishes its last one is still processed.</summary>
	[Test]
	public void ItemThatArrivesAsTheQueueFallsIdleIsProcessed() {
		// Each item is queued the moment the one before it has been processed, which is when the queue is about to fall idle
		const int itemCount = 100000;
		var processedCount = new Synchronized<int>(0);
		var queue = new ProcessingQueue<int>(_ => Increment(processedCount)) { Enabled = true };
		var clock = Stopwatch.StartNew();
		for (var item = 0; item < itemCount; item++) {
			queue.Enqueue(item);
			var deadline = clock.ElapsedMilliseconds + WaitMS;
			while (processedCount.Value <= item) {
				if (clock.ElapsedMilliseconds > deadline)
					Assert.Fail($"Item {item} was left in the queue");
			}
		}
	}

	/// <summary>An asynchronous processor is awaited, so items are processed one at a time and in arrival order.</summary>
	[Test]
	public void AsynchronousProcessorRunsOneItemAtATimeInOrder() {
		// Each item takes a different time, and its processing completes on another thread than it began on
		const int itemCount = 100;
		var processed = new SynchronizedList<int>();
		var overlap = new Overlap();
		var queue = new ProcessingQueue<int>(async item => {
			overlap.Enter();
			await Task.Delay((itemCount - item) % 4);
			await Task.Yield();
			processed.Add(item);
			overlap.Leave();
		}) { Enabled = true };
		for (var item = 0; item < itemCount; item++)
			queue.Enqueue(item);

		// No item began before the one ahead of it had completed
		Assert.That(() => processed.Count, Is.EqualTo(itemCount).After(WaitMS, PollMS));
		Assert.That(processed, Is.EqualTo(Enumerable.Range(0, itemCount)));
		Assert.That(overlap.Most, Is.EqualTo(1));
	}

	/// <summary>An asynchronous processor that has not completed holds no thread-pool thread, one queue after another.</summary>
	[Test]
	public void PendingAsynchronousProcessorHoldsNoThreadPoolThread() {
		// Each queue processes one item, and no processing completes until the test lets it
		var queueCount = Math.Clamp(Environment.ProcessorCount, 2, 8);
		var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var started = new Synchronized<int>(0);
		var completed = new Synchronized<int>(0);
		var busyBefore = BusyThreadPoolThreads();
		try {
			for (var index = 0; index < queueCount; index++) {
				var queue = new ProcessingQueue<int>(async _ => {
					Increment(started);
					await release.Task;
					Increment(completed);
				}) { Enabled = true };
				queue.Enqueue(index);
			}
			Assert.That(() => started.Value, Is.EqualTo(queueCount).After(WaitMS, PollMS), "Every queue starts its item");

			// The pool is then as free as it was before the items were queued
			Assert.That(() => BusyThreadPoolThreads(), Is.LessThanOrEqualTo(busyBefore).After(WaitMS, PollMS),
				$"{queueCount} pending processors hold thread-pool threads ({busyBefore} were busy before them)");
		} finally {
			release.SetResult();
		}

		// Every item completes once it is let go
		Assert.That(() => completed.Value, Is.EqualTo(queueCount).After(WaitMS, PollMS));
	}

	/// <summary>An asynchronous processor that reports failure or throws is notified as a synchronous one is, and the queue continues.</summary>
	[Test]
	public void AsynchronousProcessorOutcomesAreNotified() {
		// Item 1 reports failure and item 2 throws, each after its processing has left the thread it began on
		var succeeded = new SynchronizedList<int>();
		var failed = new SynchronizedList<int>();
		var errors = new SynchronizedList<(int Item, Exception Error)>();
		var queue = new ProcessingQueue<int>(async item => {
			await Task.Yield();
			Guard.Ensure(item != 2, "Expected processing failure");
			return item != 1;
		}) { Enabled = true };
		queue.Succeeded += item => succeeded.Add(item);
		queue.Failed += item => failed.Add(item);
		queue.Errors += (item, error) => errors.Add((item, error));
		for (var item = 0; item < 4; item++)
			queue.Enqueue(item);

		// Each item raised the notification of its outcome, and the items behind the two failures were processed
		Assert.That(() => succeeded.Count + failed.Count + errors.Count, Is.EqualTo(4).After(WaitMS, PollMS));
		Assert.That(succeeded, Is.EquivalentTo(new[] { 0, 3 }));
		Assert.That(failed, Is.EquivalentTo(new[] { 1 }));
		Assert.That(errors.Single().Item, Is.EqualTo(2));
		Assert.That(errors.Single().Error, Is.TypeOf<InvalidOperationException>());
	}

	/// <summary>The result that an asynchronous processor returns decides between <c>Succeeded</c> and <c>Failed</c>.</summary>
	[Test]
	public void AsynchronousProcessorResultDecidesTheNotification() {
		// Odd items return an error result
		var succeeded = new SynchronizedList<int>();
		var failed = new SynchronizedList<int>();
		var queue = new ProcessingQueue<int>(async item => {
			await Task.Yield();
			return item % 2 == 0 ? Result.Success : Result.Error("Odd item");
		}) { Enabled = true };
		queue.Succeeded += item => succeeded.Add(item);
		queue.Failed += item => failed.Add(item);
		for (var item = 0; item < 6; item++)
			queue.Enqueue(item);

		// Each item raised the notification of its result
		Assert.That(() => succeeded.Count + failed.Count, Is.EqualTo(6).After(WaitMS, PollMS));
		Assert.That(succeeded, Is.EquivalentTo(new[] { 0, 2, 4 }));
		Assert.That(failed, Is.EquivalentTo(new[] { 1, 3, 5 }));
	}

	private static void Increment(Synchronized<int> counter) {
		using (counter.EnterWriteScope())
			counter.Value++;
	}

	// The worker threads of the pool that are running work now
	private static int BusyThreadPoolThreads() {
		ThreadPool.GetMaxThreads(out var maxWorkers, out _);
		ThreadPool.GetAvailableThreads(out var availableWorkers, out _);
		return maxWorkers - availableWorkers;
	}

	/// <summary>Counts how many items are being processed at once.</summary>
	private sealed class Overlap : SynchronizedObject {
		private int _now;
		private int _most;

		public int Most {
			get {
				using (EnterReadScope())
					return _most;
			}
		}

		public void Enter() {
			using (EnterWriteScope())
				_most = Math.Max(_most, ++_now);
		}

		public void Leave() {
			using (EnterWriteScope())
				_now--;
		}
	}
}
