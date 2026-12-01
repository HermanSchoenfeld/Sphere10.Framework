// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ActionScopeTests {

	[Test]
	public void CleanupRunsAfterNormalAndExceptionalUsingBodies([Values] bool failBody) {
		var counter = new Counter();
		void Operation() {
			using var cleanup = new ActionScope<Counter>(counter, static state => state.Calls++);
			Assert.That(counter.Calls, Is.Zero);
			if (failBody)
				throw new InvalidOperationException("Body failed.");
		}
		if (failBody)
			Assert.That(Operation, Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo("Body failed."));
		else
			Operation();
		Assert.That(counter.Calls, Is.EqualTo(1));
	}

	[Test]
	public void SimpleFinalizerRunsForEveryExplicitDisposal() {
		var calls = 0;
		var cleanup = new ActionScope(() => calls++);
		cleanup.Dispose();
		cleanup.Dispose();
		Assert.That(calls, Is.EqualTo(2));
	}

	/// <summary>Asynchronous disposal runs the finalizer in the calling thread and returns a completed task.</summary>
	[TestCase(false)]
	[TestCase(true)]
	public void AsyncDisposalRunsItsFinalizerInTheCallingThread(bool withItem) {
		// The item is the one that the scope was made with.
		var calls = 0;
		var finalizerThread = 0;
		var observed = 0;
		var original = 7;
		void Finalize() {
			finalizerThread = Environment.CurrentManagedThreadId;
			calls++;
		}
		var simple = new ActionScope(Finalize);
		var generic = new ActionScope<int>(original, item => {
			observed = item;
			Finalize();
		});
		original = 9;

		// The finalizer has run when the call returns.
		var operation = withItem ? generic.DisposeAsync() : simple.DisposeAsync();
		Assert.That(operation.IsCompletedSuccessfully, Is.True);
		Assert.That(finalizerThread, Is.EqualTo(Environment.CurrentManagedThreadId));
		Assert.That(calls, Is.EqualTo(1));
		Assert.That(original, Is.EqualTo(9));
		Assert.That(observed, Is.EqualTo(withItem ? 7 : 0));
	}

	/// <summary>A finalizer that fails during asynchronous disposal fails the call, as it fails a synchronous disposal.</summary>
	[TestCase(false)]
	[TestCase(true)]
	public void AsyncDisposalThrowsFinalizerFailures(bool withItem) {
		// A finalizer that always fails.
		var calls = 0;
		void Finalize() {
			calls++;
			throw new InvalidOperationException("Finalizer failed.");
		}
		var simple = new ActionScope(Finalize);
		var generic = new ActionScope<int>(7, _ => Finalize());

		// Awaiting the disposal meets the same failure.
		Assert.That(async () => await (withItem ? generic.DisposeAsync() : simple.DisposeAsync()), Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo("Finalizer failed."));
		Assert.That(calls, Is.EqualTo(1));
	}



	[Test]
	public void GenericCleanupKeepsThePrefetchedValue() {
		var original = 7;
		var observed = 0;
		var cleanup = new ActionScope<int>(original, value => observed = value);
		original = 9;
		cleanup.Dispose();
		cleanup.Dispose();
		Assert.That(observed, Is.EqualTo(7));
		Assert.That(original, Is.EqualTo(9));
	}







	[Test]
	public void SimpleFailureDoesNotPreventLaterExplicitFinalization() {
		var calls = 0;
		var cleanup = new ActionScope(() => {
			if (++calls == 1)
				throw new InvalidOperationException("Cleanup failed.");
		});
		Assert.That(() => cleanup.Dispose(), Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo("Cleanup failed."));
		cleanup.Dispose();
		cleanup.Dispose();
		Assert.That(calls, Is.EqualTo(3));
	}

	[Test]
	public void GenericFailureDoesNotPreventLaterExplicitFinalization() {
		var counter = new Counter();
		var cleanup = new ActionScope<Counter>(counter, static state => {
			if (++state.Calls == 1)
				throw new InvalidOperationException("Cleanup failed.");
		});
		Assert.That(() => cleanup.Dispose(), Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo("Cleanup failed."));
		cleanup.Dispose();
		cleanup.Dispose();
		Assert.That(counter.Calls, Is.EqualTo(3));
	}

	[Test]
	public void SimpleFinalizerCanExplicitlyInvokeItself() {
		var calls = 0;
		var cleanup = default(ActionScope);
		cleanup = new ActionScope(() => {
			if (++calls == 1)
				cleanup.Dispose();
		});
		cleanup.Dispose();
		Assert.That(calls, Is.EqualTo(2));
	}

	[Test]
	public void GenericFinalizerCanExplicitlyInvokeItself() {
		var counter = new Counter();
		var cleanup = default(ActionScope<Counter>);
		cleanup = new ActionScope<Counter>(counter, state => {
			if (++state.Calls == 1)
				cleanup.Dispose();
		});
		cleanup.Dispose();
		Assert.That(counter.Calls, Is.EqualTo(2));
	}

	[Test]
	public void CopiesEachInvokeTheStoredFinalizer() {
		var counter = new Counter();
		var original = new ActionScope<Counter>(counter, static state => state.Calls++);
		var copy = original;
		original.Dispose();
		copy.Dispose();
		Assert.That(counter.Calls, Is.EqualTo(2));
	}

	[Test]
	public void InterfaceCallsInvokeTheFinalizerEachTime() {
		var counter = new Counter();
		var original = new ActionScope<Counter>(counter, static state => state.Calls++);
		IDisposable boxed = original;
		boxed.Dispose();
		boxed.Dispose();
		Assert.That(counter.Calls, Is.EqualTo(2));
		original.Dispose();
		Assert.That(counter.Calls, Is.EqualTo(3));
	}

	[Test]
	public void FileCleanupRetainsDeferredDeletion() {
		var path = Tools.FileSystem.GetTempFileName();
		using (Tools.Scope.DeleteFileOnDispose(path)) {
			Assert.That(File.Exists(path), Is.True);
			File.WriteAllText(path, "temporary content");
		}
		Assert.That(File.Exists(path), Is.False);
	}

	[Test]
	public void DirectoryCleanupRetainsRecursiveDeferredDeletion() {
		var directory = Tools.FileSystem.GetTempEmptyDirectory();
		using (Tools.Scope.DeleteDirOnDispose(directory)) {
			var child = Path.Combine(directory, "child");
			Directory.CreateDirectory(child);
			File.WriteAllText(Path.Combine(child, "temporary.txt"), "temporary content");
			Assert.That(Directory.Exists(directory), Is.True);
		}
		Assert.That(Directory.Exists(directory), Is.False);
	}

	private sealed class Counter {
		public int Calls { get; set; }
	}
}
