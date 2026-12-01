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
/// A data source that runs one acquisition step by step and serves its results as they arrive. Each refresh runs the acquisition's next
/// step, such as one echo request, one hop of a route or one round of a radio search, and publishes every result found so far. The steps
/// repeat every <see cref="PollingDataSource{TItem, TConcrete}.RefreshInterval"/> while the source is enabled, until the acquisition has no
/// more steps, a step fails or the run is cancelled.
/// </summary>
/// <remarks>
/// A source is one run. Its inputs are given at construction, and a new run is a new source. <see cref="StartAsync"/> runs the first step
/// at once and admits the following ones, <see cref="Cancel"/> ends the run and keeps what it found, and <see cref="Finished"/> completes
/// when the run has ended. Reading or paging the source never runs a step. A derived source says what one step does in
/// <see cref="RunStepAsync"/> and whether another follows in <see cref="HasMoreSteps"/>.
/// </remarks>
/// <typeparam name="TResult">What one result of the run is, such as one echo reply.</typeparam>
public abstract class SteppedDataSourceBase<TResult> : PollingDataSource<TResult, SteppedDataSourceBase<TResult>.Captures> {
	/// <summary>The interval between the steps of a run that has no cadence of its own, which only keeps one step from starting before the last has ended.</summary>
	public static readonly TimeSpan MinimumStepInterval = TimeSpan.FromMilliseconds(20);
	private readonly SynchronizedObject _state = new();
	private readonly List<TResult> _results = new();
	private readonly CancellationTokenSource _cancellation = new();
	private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private bool _ended;

	/// <summary>Creates a dormant run. Nothing is acquired until <see cref="StartAsync"/> or a refresh.</summary>
	/// <param name="scheduler">The started scheduler that times the steps, or null for the process-wide asynchronous scheduler.</param>
	protected SteppedDataSourceBase(Scheduler scheduler = null)
		: base(new Captures(), scheduler) {
		// The served captures fetch through this run, and steps follow one another as closely as the scheduler allows.
		InternalDataSource.Owner = this;
		RefreshInterval = MinimumStepInterval;
	}

	/// <summary>Every result found so far, in the order the steps found them.</summary>
	public TResult[] Results {
		get {
			// The run's own list holds a result before the capture that serves it is published.
			using (_state.EnterReadScope())
				return _results.ToArray();
		}
	}

	/// <summary>Whether the run has ended, because it ran its last step, a step failed or it was cancelled.</summary>
	public bool HasEnded {
		get {
			// The flag is set once and never cleared.
			using (_state.EnterReadScope())
				return _ended;
		}
	}

	/// <summary>Completes when the run has ended and its last results are published. Faults with the error of a step that failed.</summary>
	public Task Finished => _finished.Task;

	/// <summary>Whether the run has another step to run after the steps run so far.</summary>
	protected abstract bool HasMoreSteps { get; }

	/// <summary>Runs the first step now and admits the following steps on the refresh interval.</summary>
	/// <param name="cancellationToken">Ends only this caller's wait for the first step. <see cref="Cancel"/> ends the run.</param>
	public async Task StartAsync(CancellationToken cancellationToken = default) {
		// The scheduler's first tick comes one interval from now, so the first step is run directly.
		await RefreshAsync(cancellationToken).ConfigureAwait(false);
		if (!HasEnded)
			Enabled = true;
	}

	/// <summary>Ends the run, cancelling the step in progress. The results found so far stay served.</summary>
	public void Cancel() {
		// A step in progress ends through the token, and a run between two steps ends here.
		Tools.Exceptions.ExecuteCapturingException(_cancellation.Cancel, out _);
		End(null);
	}

	/// <summary>Runs one step and returns the results it found, which may be none.</summary>
	/// <param name="cancellationToken">Cancelled when the run is cancelled or its source is stopped.</param>
	protected abstract Task<TResult[]> RunStepAsync(CancellationToken cancellationToken);

	/// <summary>Releases the run's cancellation once its last step has drained, and completes <see cref="Finished"/> for a run that was
	/// stopped while running.</summary>
	protected override Task ReleaseAsync() {
		// A stopped run has ended, whatever it had left to do.
		End(null);
		_cancellation.Dispose();
		return base.ReleaseAsync();
	}

	// The fetch of each capture: runs the next step, unless the run has ended, and returns every result so far.
	private async Task<TResult[]> CollectAsync(CancellationToken lifetime) {
		// A run that has ended serves what it found.
		if (HasEnded)
			return Results;

		// One step runs under the source's lifetime and the run's own cancellation.
		TResult[] found = null;
		using var linked = CancellationTokenSource.CreateLinkedTokenSource(lifetime, _cancellation.Token);
		var step = linked.Token;
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => found = await RunStepAsync(step).ConfigureAwait(false)).ConfigureAwait(false);
		if (found != null)
			using (_state.EnterWriteScope())
				_results.AddRange(found);

		// The run ends with its last step, with a step that failed and with its cancellation, which is not a failure.
		if (error != null || !HasMoreSteps)
			End(error is OperationCanceledException ? null : error);
		return Results;
	}

	// Ends the run once. Finished follows the publication of the step in progress, so that whoever awaits it reads the last results.
	private void End(Exception error) {
		// Only the first end counts, and it stops the cadence.
		using (_state.EnterWriteScope()) {
			if (_ended)
				return;
			_ended = true;
		}
		Enabled = false;

		// The refresh in progress, if any, is the one that publishes the final results.
		var publication = IsStopped ? Task.CompletedTask : Completion;
		_ = Task.Run(async () => {
			await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => publication).ConfigureAwait(false);
			if (error == null)
				_finished.TrySetResult();
			else
				_finished.TrySetException(error);
		});
	}

	#region Inner Types

	/// <summary>Refreshes the served results by running the next step of its owning run.</summary>
	public sealed class Captures : RefreshableDataSourceBase<TResult, Capture> {
		/// <summary>Begins with an empty capture, so the first read runs no step.</summary>
		internal Captures()
			: base(new Capture(Array.Empty<TResult>()), true) {
		}

		/// <summary>The run whose steps the captures run, assigned by its constructor.</summary>
		internal SteppedDataSourceBase<TResult> Owner { get; set; }

		/// <summary>Creates the capture whose load runs the owner's next step.</summary>
		protected override Capture CreateDataSource() {
			// The owner is assigned before anything can refresh.
			Guard.Ensure(Owner != null, "The run owns this refreshable source.");
			return new Capture(Owner);
		}
	}

	/// <summary>The results a run has found up to one of its steps, fetched by running that step.</summary>
	public sealed class Capture : AsyncListDataSource<TResult> {
		private readonly SteppedDataSourceBase<TResult> _owner;

		/// <summary>A capture that runs the owner's next step when it is loaded.</summary>
		internal Capture(SteppedDataSourceBase<TResult> owner) => _owner = owner;

		/// <summary>A capture that already holds its rows.</summary>
		internal Capture(IEnumerable<TResult> rows)
			: base(rows) {
		}

		/// <summary>Results can be read, searched, sorted and paged, and the source notifies when a step has added to them.</summary>
		public override DataSourceCapabilities Capabilities => DataSourceCapabilities.ReadOnly | DataSourceCapabilities.CanNotify;

		/// <summary>Runs the owner's next step and returns every result so far.</summary>
		protected override async Task<IEnumerable<TResult>> FetchAsync(CancellationToken cancellationToken)
			=> await _owner.CollectAsync(cancellationToken).ConfigureAwait(false);

		/// <summary>Formats a value for searching and sorting as the Framework's data sources do.</summary>
		protected override string FormatValue(object value) => DataSourceFormatting.Value(value);
	}

	#endregion
}
