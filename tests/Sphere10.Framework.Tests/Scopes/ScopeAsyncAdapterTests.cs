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
public class ScopeAsyncAdapterTests {
	[Test]
	public async Task UnconstructedResourceScopesDoNotSilentlyDispose([Values(0, 1, 2)] int resource) {
		IScope scope = resource switch {
			0 => default(Hashers.HasherScope),
			1 => default(RestorePositionScope),
			_ => default(PageScope<int>)
		};
		Assert.That(scope.Dispose, Throws.TypeOf<NullReferenceException>());
		await Assert.ThatAsync(async () => await scope.DisposeAsync(), Throws.TypeOf<NullReferenceException>());
	}

	/// <summary>Asynchronous disposal runs the cleanup in the calling thread and returns a completed task.</summary>
	[TestCase(false)]
	[TestCase(true)]
	public void AsyncFinalizationRunsInTheCallingThread(bool restorePosition) {
		// The cleanup notes the thread that runs it.
		var cleanupThread = 0;
		Action finalize = () => cleanupThread = Environment.CurrentManagedThreadId;
		using var stream = new FinalizationStream(finalize);
		IAsyncDisposable scope = restorePosition ? new RestorePositionScope(stream, 7) : new PageScope<int>(finalize);

		// The cleanup has run when the call returns.
		var operation = scope.DisposeAsync();
		Assert.That(operation.IsCompletedSuccessfully, Is.True);
		Assert.That(cleanupThread, Is.EqualTo(Environment.CurrentManagedThreadId));
		if (restorePosition)
			Assert.That(stream.Position, Is.EqualTo(7));
	}

	/// <summary>A cleanup that fails during asynchronous disposal fails the call.</summary>
	[TestCase(false)]
	[TestCase(true)]
	public void AsyncFinalizationThrowsCleanupFailures(bool restorePosition) {
		// A cleanup that always fails.
		Action finalize = () => throw new IOException("Finalization failed.");
		using var stream = new FinalizationStream(finalize);
		IAsyncDisposable scope = restorePosition ? new RestorePositionScope(stream, 7) : new PageScope<int>(finalize);

		// Awaiting the disposal meets the failure.
		Assert.That(async () => await scope.DisposeAsync(), Throws.TypeOf<IOException>().With.Message.EqualTo("Finalization failed."));
	}

	private sealed class FinalizationStream : MemoryStream {
		private readonly Action _finalize;

		public FinalizationStream(Action finalize) : base(new byte[16]) => _finalize = finalize;

		public override long Position {
			get => base.Position;
			set {
				_finalize();
				base.Position = value;
			}
		}
	}
}
