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
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>What every probe source does, shown with a probe whose steps are scripted: one step per refresh, results served as they
/// arrive, and a run that ends with its last step, a failed step, its cancellation or the stopping of its source.</summary>
[TestFixture]
public class NetworkProbeDataSourceTests {
	[Test]
	public async Task EachRefreshRunsOneStepAndServesEveryResultSoFar() {
		// A probe of three steps on a scheduler that never ticks, so the test runs each step itself
		await using var probe = new ScriptedProbe(new ManualScheduler(), new[] { "a" }, new[] { "b", "c" }, Array.Empty<string>());
		var changes = new Synchronized<int>(0);
		probe.Changed += () => {
			using (changes.EnterWriteScope())
				changes.Value++;
		};
		Assert.That(probe.Capabilities.HasFlag(DataSourceCapabilities.CanNotify), Is.True);

		// Reading a dormant probe runs nothing
		Assert.That((await probe.ReadRangeAsync(null, 10, 0, null, SortDirection.None)).Items, Is.Empty);
		Assert.That(probe.StepsRun, Is.Zero, "Reading or paging never runs a step.");
		Assert.That(probe.Enabled, Is.False);

		// Starting runs the first step at once and admits the next ones
		await probe.StartAsync();
		Assert.That(probe.Results, Is.EqualTo(new[] { "a" }));
		Assert.That((await probe.ReadRangeAsync(null, 10, 0, null, SortDirection.None)).Items, Is.EqualTo(new[] { "a" }));
		Assert.That(probe.Enabled, Is.True);
		Assert.That(probe.HasEnded, Is.False);
		Assert.That(probe.Finished.IsCompleted, Is.False);

		// Each further refresh runs one step, and the last one ends the run
		await probe.RefreshAsync();
		Assert.That(probe.Results, Is.EqualTo(new[] { "a", "b", "c" }));
		await probe.RefreshAsync();
		await probe.Finished;
		Assert.That(probe.HasEnded, Is.True);
		Assert.That(probe.Enabled, Is.False, "A probe that has ended asks for no more steps.");
		Assert.That((await probe.ReadRangeAsync(null, 10, 0, null, SortDirection.None)).Items, Is.EqualTo(new[] { "a", "b", "c" }));
		Assert.That(changes.Value, Is.EqualTo(3), "Each step publishes once.");

		// A refresh after the end runs no step and keeps the results
		await probe.RefreshAsync();
		Assert.That(probe.StepsRun, Is.EqualTo(3));
		Assert.That(probe.Results, Is.EqualTo(new[] { "a", "b", "c" }));
	}

	[Test]
	public async Task TheStepsFollowOneAnotherOnTheSchedulerUntilTheProbeEnds() {
		// The process-wide scheduler ticks every twenty milliseconds
		await using var probe = new ScriptedProbe(null, new[] { "a" }, new[] { "b" }, new[] { "c" }, new[] { "d" });
		await probe.StartAsync();
		await probe.Finished.WaitAsync(TimeSpan.FromSeconds(30));
		Assert.That(probe.Results, Is.EqualTo(new[] { "a", "b", "c", "d" }));
		Assert.That(probe.StepsRun, Is.EqualTo(4), "No step runs twice and none runs after the last.");
	}

	[Test]
	public async Task AStepThatFailsEndsTheRunWithItsErrorAndKeepsTheResultsBeforeIt() {
		await using var probe = new ScriptedProbe(new ManualScheduler(), new[] { "a" }, null, new[] { "never" });
		await probe.StartAsync();
		await probe.RefreshAsync();
		Assert.That(async () => await probe.Finished, Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo("Step 2 failed."));
		Assert.That(probe.HasEnded, Is.True);
		Assert.That(probe.Enabled, Is.False);
		Assert.That(probe.Results, Is.EqualTo(new[] { "a" }));
		await probe.RefreshAsync();
		Assert.That(probe.StepsRun, Is.EqualTo(2), "No step runs after the failed one.");
	}

	[Test]
	public async Task CancellingEndsTheStepInProgressAndKeepsWhatWasFound() {
		// The second step waits until it is cancelled
		await using var probe = new ScriptedProbe(new ManualScheduler(), new[] { "a" }, new[] { "b" }) { BlockedStep = 2 };
		await probe.StartAsync();
		var second = probe.RefreshAsync();
		await probe.StepStarted.WaitAsync(TimeSpan.FromSeconds(10));
		probe.Cancel();
		await second;
		await probe.Finished;
		Assert.That(probe.Finished.IsCompletedSuccessfully, Is.True, "A cancelled probe has not failed.");
		Assert.That(probe.Results, Is.EqualTo(new[] { "a" }));
		Assert.That((await probe.ReadRangeAsync(null, 10, 0, null, SortDirection.None)).Items, Is.EqualTo(new[] { "a" }), "The results stay served.");
		Assert.That(probe.Enabled, Is.False);
	}

	[Test]
	public async Task CancellingBetweenTwoStepsAndStoppingTheSourceBothEndTheRun() {
		// Cancelled while no step runs
		await using var cancelled = new ScriptedProbe(new ManualScheduler(), new[] { "a" }, new[] { "b" });
		await cancelled.StartAsync();
		cancelled.Cancel();
		await cancelled.Finished;
		await cancelled.RefreshAsync();
		Assert.That(cancelled.StepsRun, Is.EqualTo(1));

		// Stopped while it has steps left
		var stopped = new ScriptedProbe(new ManualScheduler(), new[] { "a" }, new[] { "b" });
		await stopped.StartAsync();
		await stopped.StopAsync();
		await stopped.Finished;
		Assert.That(stopped.HasEnded, Is.True);
		Assert.That(() => stopped.Cancel(), Throws.Nothing, "Cancelling a stopped probe is harmless.");
	}

	#region Inner Types

	/// <summary>A probe whose steps return the given results in turn. A null step fails, and one step can be made to wait for its cancellation.</summary>
	private sealed class ScriptedProbe : NetworkProbeDataSourceBase<string> {
		private readonly string[][] _steps;
		private readonly TaskCompletionSource _stepStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
		private readonly Synchronized<int> _stepsRun = new(0);

		public ScriptedProbe(Scheduler scheduler, params string[][] steps)
			: base(scheduler) => _steps = steps;

		public int BlockedStep { get; init; }

		public int StepsRun => _stepsRun.Value;

		public Task StepStarted => _stepStarted.Task;

		protected override bool HasMoreSteps => StepsRun < _steps.Length;

		protected override async Task<string[]> RunStepAsync(CancellationToken cancellationToken) {
			int step;
			using (_stepsRun.EnterWriteScope())
				step = ++_stepsRun.Value;
			if (step == BlockedStep) {
				_stepStarted.TrySetResult();
				await Task.Delay(Timeout.Infinite, cancellationToken);
			}
			return _steps[step - 1] ?? throw new InvalidOperationException($"Step {step} failed.");
		}
	}

	/// <summary>A scheduler that holds the jobs it is given and never runs them, so a test decides when each step runs.</summary>
	private sealed class ManualScheduler : Scheduler {
		private readonly SynchronizedObject _state = new();
		private readonly List<IJob> _jobs = new();

		public override void AddJob(IJob job) {
			using (_state.EnterWriteScope())
				_jobs.Add(job);
		}

		public override void RemoveJob(IJob job) {
			using (_state.EnterWriteScope())
				_jobs.Remove(job);
		}

		public override void Start() {
		}

		public override void Stop() {
		}
	}

	#endregion
}
