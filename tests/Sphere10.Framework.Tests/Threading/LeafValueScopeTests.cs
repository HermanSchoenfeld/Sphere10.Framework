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
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class LeafValueScopeTests {

	[Test]
	public void SemaphoreScopeReleasesItsAcquiredPermit() {
		using var semaphore = new SemaphoreSlim(1, 1);
		var scope = semaphore.EnterWaitScope();
		Assert.That(semaphore.CurrentCount, Is.Zero);
		scope.Dispose();
		Assert.That(semaphore.CurrentCount, Is.EqualTo(1));
	}

	[Test]
	public void FastLockScopesRetainNestedAcquisitions() {
		var gate = new FastLock();
		using (gate.EnterLockScope()) {
			var inner = gate.EnterLockScope();
			inner.Dispose();
		}
		using var next = gate.EnterLockScope();
	}

	[Test]
	public void NonReentrantScopeRejectsReentryAndReleasesItsAcquisition() {
		var gate = new NonReentrantLock();
		var scope = gate.EnterLockScope();
		Assert.That(gate.IsLocked, Is.True);
		Assert.That(() => gate.EnterLockScope(), Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo("Reentry is not allowed."));
		scope.Dispose();
		Assert.That(gate.IsLocked, Is.False);
		using var next = gate.EnterLockScope();
		Assert.That(gate.IsLocked, Is.True);
	}

	[Test]
	public void NonReentrantScopeCanRetryOnTheOwnerThreadAfterWrongThreadDisposal() {
		var gate = new NonReentrantLock();
		var scope = gate.EnterLockScope();
		Exception error = null;
		var otherThread = new Thread(() => Tools.Exceptions.ExecuteCapturingException(() => scope.Dispose(), out error));
		otherThread.Start();
		Assert.That(otherThread.Join(TimeSpan.FromSeconds(3)), Is.True);
		Assert.That(error, Is.TypeOf<InvalidOperationException>());
		Assert.That(gate.IsLocked, Is.True);
		scope.Dispose();
		Assert.That(gate.IsLocked, Is.False);
	}

	[Test]
	public void FastLockScopeRejectsAsyncDisposalWithoutReleasingItsAcquisition() {
		var gate = new FastLock();
		var scope = gate.EnterLockScope();
		try {
			AssertAsyncDisposalRejected(scope);
			Assert.That(scope.Item.IsWriteLockHeld, Is.True);
		} finally {
			scope.Dispose();
		}
		Assert.That(scope.Item.IsWriteLockHeld, Is.False);
		using var next = gate.EnterLockScope();
		Assert.That(next.Item.IsWriteLockHeld, Is.True);
	}

	[Test]
	public void NonReentrantScopeRejectsAsyncDisposalWithoutReleasingItsAcquisition() {
		var gate = new NonReentrantLock();
		var scope = gate.EnterLockScope();
		try {
			AssertAsyncDisposalRejected(scope);
			Assert.That(gate.IsLocked, Is.True);
		} finally {
			scope.Dispose();
		}
		Assert.That(gate.IsLocked, Is.False);
		using var next = gate.EnterLockScope();
		Assert.That(gate.IsLocked, Is.True);
	}

	[TestCase(0)]
	[TestCase(1)]
	[TestCase(2)]
	public void ProducerConsumerScopesRejectAsyncDisposalWithoutReleasingTheirMonitor(int kind) {
		using var gate = new ProducerConsumerLock();
		using var semaphore = new SemaphoreSlim(1, 1);
		ProducerConsumerScope Acquire() => kind switch {
			0 => gate.ProducerBlockUntil(static () => true),
			1 => gate.ConsumerBlockUntil(static () => true),
			2 => gate.BlockUntil(semaphore, static () => true),
			_ => throw new ArgumentOutOfRangeException(nameof(kind))
		};
		var scope = Acquire();
		try {
			AssertAsyncDisposalRejected(scope);
			Assert.That(Monitor.IsEntered(gate.SharedLock), Is.True);
		} finally {
			scope.Dispose();
		}
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
		using var next = Acquire();
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.True);
	}

	/// <summary>Disposing the lock while a scope waits for its condition fails the construction, which returns the permit and leaves the monitor.</summary>
	[Test]
	public void DisposedProducerConsumerLockUnwindsItsPendingAcquisition() {
		// The condition disposes the lock and fails, and the bound wakes a scope that kept waiting
		using var gate = new ProducerConsumerLock();
		using var semaphore = new SemaphoreSlim(1, 1);
		using var bound = new WaitBound(gate);
		Assert.That(() => gate.BlockUntil(semaphore, () => {
			bound.ThrowIfExpired();
			gate.Dispose();
			return false;
		}), Throws.TypeOf<ObjectDisposedException>());
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
		Assert.That(semaphore.CurrentCount, Is.EqualTo(1));
	}

	/// <summary>A missing owner, semaphore or condition is rejected before the constructor takes a permit or the monitor.</summary>
	[TestCase("owner")]
	[TestCase("semaphore")]
	[TestCase("condition")]
	public void ProducerConsumerScopeChecksItsArgumentsBeforeTakingAnything(string missing) {
		// A rejected construction takes neither a permit nor the monitor
		using var gate = new ProducerConsumerLock();
		using var semaphore = new SemaphoreSlim(1, 1);
		var owner = missing == "owner" ? null : gate;
		var role = missing == "semaphore" ? null : semaphore;
		Func<bool> condition = missing == "condition" ? null : static () => true;
		Assert.That(() => new ProducerConsumerScope(owner, role, condition), Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo(missing));
		Assert.That(semaphore.CurrentCount, Is.EqualTo(1));
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
	}

	/// <summary>The constructor takes one permit and the monitor and checks the condition under the monitor, and disposal returns both once.</summary>
	[Test]
	public void ProducerConsumerScopeTakesAPermitAndTheMonitorWhenCreated() {
		// Creating the scope takes one permit and the monitor, and checks the condition once while it holds the monitor
		using var gate = new ProducerConsumerLock();
		using var semaphore = new SemaphoreSlim(2, 2);
		var checks = 0;
		var checkedUnderMonitor = true;
		var condition = () => {
			checks++;
			checkedUnderMonitor &= Monitor.IsEntered(gate.SharedLock);
			return true;
		};
		var scope = new ProducerConsumerScope(gate, semaphore, condition);
		Assert.That(semaphore.CurrentCount, Is.EqualTo(1));
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.True);
		Assert.That(checks, Is.EqualTo(1));
		Assert.That(checkedUnderMonitor, Is.True);

		// Disposing the scope leaves the monitor once and returns its one permit
		scope.Dispose();
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
		Assert.That(semaphore.CurrentCount, Is.EqualTo(2));
	}

	/// <summary>While its condition is false the constructor waits on the monitor, so another thread can enter it and make the condition true.</summary>
	[Test]
	public void ProducerConsumerScopeWaitsOnTheMonitorUntilItsConditionHolds() {
		// The first check fails and starts a thread that makes the condition true under the monitor, which it can enter only while the constructor waits
		using var gate = new ProducerConsumerLock();
		using var semaphore = new SemaphoreSlim(1, 1);
		var ready = false;
		var checks = 0;
		Thread helper = null;
		var condition = () => {
			// A constructor that checked again without waiting would starve the helper, so give up after many checks
			if (++checks > 1000)
				throw new TimeoutException("The condition was checked again without waiting on the monitor.");
			if (helper is null) {
				helper = new Thread(() => {
					using (Tools.Threads.EnterLockScope(gate.SharedLock)) {
						ready = true;
						gate.Pulse();
					}
				});
				helper.Start();
			}
			return ready;
		};
		var scope = new ProducerConsumerScope(gate, semaphore, condition);

		// The helper's pulse woke the constructor, which checked the condition again and kept the monitor and the permit
		Assert.That(checks, Is.EqualTo(2));
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.True);
		Assert.That(semaphore.CurrentCount, Is.Zero);
		scope.Dispose();
		Assert.That(helper.Join(TimeSpan.FromSeconds(10)), Is.True);
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
		Assert.That(semaphore.CurrentCount, Is.EqualTo(1));
	}

	/// <summary>A condition that throws makes the constructor leave its own monitor entry and return its permit.</summary>
	[Test]
	public void ProducerConsumerScopeUnwindsWhenItsConditionThrows([Values] bool hasOuterMonitor) {
		// A monitor entered outside the scope stays entered after the failed construction leaves its own entry
		using var gate = new ProducerConsumerLock();
		using var semaphore = new SemaphoreSlim(1, 1);
		Func<bool> condition = () => throw new InvalidOperationException("condition failed");
		MonitorScope? outer = hasOuterMonitor ? Tools.Threads.EnterLockScope(gate.SharedLock) : null;
		Assert.That(() => new ProducerConsumerScope(gate, semaphore, condition),
			Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo("condition failed"));
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.EqualTo(hasOuterMonitor));
		Assert.That(semaphore.CurrentCount, Is.EqualTo(1));
		outer?.Dispose();
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
	}

	/// <summary>A disposed owner fails the construction even when the condition holds.</summary>
	[Test]
	public void ProducerConsumerScopeThrowsWhenItsOwnerIsDisposedThoughItsConditionHolds() {
		// The condition disposes the owner and still holds, so only the disposal check can fail the construction
		using var gate = new ProducerConsumerLock();
		using var semaphore = new SemaphoreSlim(1, 1);
		using var bound = new WaitBound(gate);
		Func<bool> condition = () => {
			bound.ThrowIfExpired();
			gate.Dispose();
			return true;
		};
		Assert.That(() => new ProducerConsumerScope(gate, semaphore, condition), Throws.TypeOf<ObjectDisposedException>());
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
		Assert.That(semaphore.CurrentCount, Is.EqualTo(1));
	}

	/// <summary>
	/// Disposing the lock wakes a scope that waits on the monitor and one that waits for the role's permit, and each construction throws
	/// <see cref="ObjectDisposedException"/>.
	/// </summary>
	[Test]
	public void DisposingTheLockWakesEveryWaitingScope() {
		// One producer waits on the monitor for a condition that never holds, and the next waits for the producer permit that the first holds
		var gate = new ProducerConsumerLock();
		var errors = new Exception[2];
		using var checking = new ManualResetEventSlim();
		var first = StartProducer(0, () => {
			checking.Set();
			return false;
		});
		Assert.That(checking.Wait(TimeSpan.FromSeconds(10)), Is.True);
		var second = StartProducer(1, static () => false);
		Assert.That(SpinWait.SpinUntil(() => second.ThreadState.HasFlag(ThreadState.WaitSleepJoin), TimeSpan.FromSeconds(10)), Is.True);

		// Disposal ends both waits
		gate.Dispose();
		Assert.That(first.Join(TimeSpan.FromSeconds(10)), Is.True, "The scope waiting on the monitor never woke.");
		Assert.That(second.Join(TimeSpan.FromSeconds(10)), Is.True, "The scope waiting for the permit never woke.");
		Assert.That(errors, Is.All.TypeOf<ObjectDisposedException>());

		// Each thread records why its scope failed
		Thread StartProducer(int index, Func<bool> condition) {
			var thread = new Thread(() => {
				try {
					using var scope = gate.ProducerBlockUntil(condition);
				} catch (Exception error) {
					errors[index] = error;
				}
			}) { IsBackground = true };
			thread.Start();
			return thread;
		}
	}

	/// <summary>A scope held while its lock is disposed still releases its permit and monitor, and the disposed lock then refuses new scopes.</summary>
	[Test]
	public void AScopeHeldWhileItsLockIsDisposedStillReleases() {
		// The scope outlives the lock it came from
		var gate = new ProducerConsumerLock();
		var scope = gate.ConsumerBlockUntil(static () => true);
		gate.Dispose();
		Assert.That(() => scope.Dispose(), Throws.Nothing);
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
		Assert.That(() => gate.ConsumerBlockUntil(static () => true), Throws.TypeOf<ObjectDisposedException>());
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
	}

	/// <summary>A lock refuses a missing shared lock object, which every scope would otherwise fail to enter after taking a permit.</summary>
	[Test]
	public void ProducerConsumerLockRequiresASharedLock()
		=> Assert.That(() => new ProducerConsumerLock(null), Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("sharedLock"));

	/// <summary>A scope whose condition is false pulses the monitor before it waits, so another waiting scope checks its condition again.</summary>
	[Test]
	public void ProducerConsumerScopePulsesBeforeWaitingSoAnotherWaiterChecksAgain() {
		// The first scope waits for a flag that the second scope's condition sets before it fails once and waits too
		using var gate = new ProducerConsumerLock();
		using var firstSemaphore = new SemaphoreSlim(1, 1);
		using var secondSemaphore = new SemaphoreSlim(1, 1);
		var flag = false;
		var secondChecks = 0;
		var first = new ScopeWaiter(gate, firstSemaphore, () => flag);
		Assert.That(SpinWait.SpinUntil(() => first.Checks > 0, TimeSpan.FromSeconds(10)), Is.True);
		var second = new ScopeWaiter(gate, secondSemaphore, () => {
			flag = true;
			return ++secondChecks > 1;
		});

		// Only the second scope's pulse before its wait wakes the first, whose disposal then wakes the second
		Assert.That(first.Thread.Join(TimeSpan.FromSeconds(10)), Is.True);
		Assert.That(first.Error, Is.Null);
		Assert.That(first.Checks, Is.EqualTo(2));
		Assert.That(second.Thread.Join(TimeSpan.FromSeconds(10)), Is.True);
		Assert.That(second.Error, Is.Null);
	}

	/// <summary>A construction whose condition throws pulses the monitor before it leaves it, so a waiting scope checks its condition again.</summary>
	[Test]
	public void FailedProducerConsumerScopePulsesBeforeLeavingTheMonitor() {
		// A scope waits for a flag that the condition of a second scope sets before it throws
		using var gate = new ProducerConsumerLock();
		using var waiterSemaphore = new SemaphoreSlim(1, 1);
		using var semaphore = new SemaphoreSlim(1, 1);
		var flag = false;
		var waiter = new ScopeWaiter(gate, waiterSemaphore, () => flag);
		Assert.That(SpinWait.SpinUntil(() => waiter.Checks > 0, TimeSpan.FromSeconds(10)), Is.True);
		Func<bool> condition = () => {
			flag = true;
			throw new InvalidOperationException("condition failed");
		};
		Assert.That(() => new ProducerConsumerScope(gate, semaphore, condition), Throws.TypeOf<InvalidOperationException>());

		// Only the failed construction's pulse wakes the waiting scope, which checks again and finds the flag set
		Assert.That(waiter.Thread.Join(TimeSpan.FromSeconds(10)), Is.True);
		Assert.That(waiter.Error, Is.Null);
		Assert.That(waiter.Checks, Is.EqualTo(2));
		Assert.That(semaphore.CurrentCount, Is.EqualTo(1));
	}

	/// <summary>A construction interrupted while it enters the monitor returns its permit and does not touch the monitor that it never entered.</summary>
	[Test]
	public void InterruptedProducerConsumerScopeReturnsItsPermitWithoutTouchingTheMonitor() {
		// The test holds the monitor, so a scope created on another thread takes its permit and blocks entering the monitor
		using var gate = new ProducerConsumerLock();
		using var semaphore = new SemaphoreSlim(1, 1);
		using (Tools.Threads.EnterLockScope(gate.SharedLock)) {
			var waiter = new ScopeWaiter(gate, semaphore, static () => true);
			Assert.That(SpinWait.SpinUntil(() => semaphore.CurrentCount == 0, TimeSpan.FromSeconds(10)), Is.True);

			// The interrupt ends the blocked entry, so the construction returns its permit and leaves the monitor to the test
			waiter.Thread.Interrupt();
			Assert.That(waiter.Thread.Join(TimeSpan.FromSeconds(10)), Is.True);
			Assert.That(waiter.Error, Is.TypeOf<ThreadInterruptedException>());
			Assert.That(semaphore.CurrentCount, Is.EqualTo(1));
			Assert.That(Monitor.IsEntered(gate.SharedLock), Is.True);
		}
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
	}

	[Test]
	public void MonitorHelperScopesRetainRecursionAndRelease() {
		var sharedLock = new object();
		using (Tools.Threads.EnterLockScope(sharedLock)) {
			Assert.That(Monitor.IsEntered(sharedLock), Is.True);
			using (Tools.Threads.EnterLockScope(sharedLock))
				Assert.That(Monitor.IsEntered(sharedLock), Is.True);
			Assert.That(Monitor.IsEntered(sharedLock), Is.True);
		}
		Assert.That(Monitor.IsEntered(sharedLock), Is.False);
	}

	[Test]
	public void MonitorScopeRejectsAsyncDisposalWithoutReleasingItsAcquisition() {
		var sharedLock = new object();
		var scope = Tools.Threads.EnterLockScope(sharedLock);
		try {
			AssertAsyncDisposalRejected(scope);
			Assert.That(Monitor.IsEntered(sharedLock), Is.True);
		} finally {
			scope.Dispose();
		}
		Assert.That(Monitor.IsEntered(sharedLock), Is.False);
	}

	[Test]
	public void MonitorScopeCanRetryOnTheOwnerThreadAfterWrongThreadDisposal() {
		var sharedLock = new object();
		var scope = Tools.Threads.EnterLockScope(sharedLock);
		Exception error = null;
		var otherThread = new Thread(() => Tools.Exceptions.ExecuteCapturingException(scope.Dispose, out error));
		otherThread.Start();
		Assert.That(otherThread.Join(TimeSpan.FromSeconds(3)), Is.True);
		Assert.That(error, Is.TypeOf<SynchronizationLockException>());
		Assert.That(Monitor.IsEntered(sharedLock), Is.True);
		scope.Dispose();
		Assert.That(Monitor.IsEntered(sharedLock), Is.False);
	}

	[Test]
	public void ProducerConsumerConditionFailureReleasesOnlyItsOwnAcquisition() {
		using var gate = new ProducerConsumerLock();
		using var semaphore = new SemaphoreSlim(1, 1);
		using (Tools.Threads.EnterLockScope(gate.SharedLock)) {
			Assert.That(() => gate.BlockUntil(semaphore, () => throw new InvalidOperationException("condition failed")),
				Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo("condition failed"));
			Assert.That(Monitor.IsEntered(gate.SharedLock), Is.True);
			Assert.That(semaphore.CurrentCount, Is.EqualTo(1));
		}
		Assert.That(Monitor.IsEntered(gate.SharedLock), Is.False);
		using var next = gate.BlockUntil(semaphore, static () => true);
		Assert.That(semaphore.CurrentCount, Is.Zero);
	}


	private static void AssertAsyncDisposalRejected<TScope>(TScope scope)
		where TScope : struct, IScope {
		var operation = ValueTask.CompletedTask;
		Assert.That(() => { operation = scope.DisposeAsync(); }, Throws.Nothing);
		Assert.That(operation.IsCompleted, Is.True);
		Assert.That(operation.IsCompletedSuccessfully, Is.False);
		Assert.That(() => operation.GetAwaiter().GetResult(), Throws.TypeOf<NotSupportedException>());
	}

	/// <summary>Pulses a producer-consumer lock once ten seconds have passed, so that a scope still waiting there checks its condition again.</summary>
	/// <remarks>A condition that calls <see cref="ThrowIfExpired"/> then fails the test instead of letting the wait hang the run.</remarks>
	private sealed class WaitBound : IDisposable {
		private readonly Timer _timer;
		private volatile bool _expired;

		/// <summary>Starts the ten seconds after which the bound pulses <paramref name="gate"/>.</summary>
		public WaitBound(ProducerConsumerLock gate)
			=> _timer = new Timer(_ => {
				_expired = true;
				gate.Pulse();
			}, null, TimeSpan.FromSeconds(10), Timeout.InfiniteTimeSpan);

		/// <summary>Throws <see cref="TimeoutException"/> once the bound has passed.</summary>
		public void ThrowIfExpired() {
			// A condition checked again after the bound's pulse ends the wait with this exception
			if (_expired)
				throw new TimeoutException("The scope was still waiting when the bound passed.");
		}

		/// <summary>Stops the timer, so a test that ended in time is never pulsed.</summary>
		public void Dispose() => _timer.Dispose();
	}

	/// <summary>Creates a producer-consumer scope on a background thread, counts its condition checks and disposes the scope there once it is created.</summary>
	/// <remarks>
	/// The condition fails after a thousand checks, and the thread leaves the monitor before it ends, so a broken scope fails the test instead of
	/// hanging it.
	/// </remarks>
	private sealed class ScopeWaiter {
		private int _checks;

		/// <summary>Starts the thread that creates and disposes the scope.</summary>
		public ScopeWaiter(ProducerConsumerLock gate, SemaphoreSlim semaphore, Func<bool> condition) {
			// The thread records why the scope failed instead of letting the exception end the test host
			Thread = new Thread(() => {
				try {
					using var scope = new ProducerConsumerScope(gate, semaphore, () => {
						if (Interlocked.Increment(ref _checks) > 1000)
							throw new TimeoutException("The condition was checked again without waiting on the monitor.");
						return condition();
					});
				} catch (Exception error) {
					Error = error;
				} finally {
					// A thread that ended inside the monitor would block every later entry
					while (Monitor.IsEntered(gate.SharedLock)) {
						Error ??= new SynchronizationLockException("The thread still held the monitor after the scope ended.");
						Monitor.Exit(gate.SharedLock);
					}
				}
			}) { IsBackground = true };
			Thread.Start();
		}

		/// <summary>The thread that creates and disposes the scope.</summary>
		public Thread Thread { get; }

		/// <summary>How often the scope has checked its condition.</summary>
		public int Checks => Volatile.Read(ref _checks);

		/// <summary>The exception that ended the scope's construction or disposal, or null when both completed.</summary>
		public Exception Error { get; private set; }
	}
}
