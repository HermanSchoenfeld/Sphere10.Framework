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
using Sphere10.Framework.Data;
using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>
/// Tests what happens at the same time on one orchestrator: several instances side by side, calls while a step runs, starts while the
/// orchestrator starts or stops, and what a step or a trigger block leaves running.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class WorkflowConcurrencyTests {

	/// <summary>How long a test waits for something that has to happen before it fails.</summary>
	private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

	/// <summary>
	/// While a step of one instance runs, other instances start, run and take triggers, and the busy instance is described as it was stored
	/// before the step. Only a call that needs the busy instance itself waits for the step.
	/// </summary>
	[Test]
	public async Task RunningStep_HoldsUpItsOwnInstanceOnly() {
		// An instance whose step runs until the test lets it go
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		using var hasEntered = new ManualResetEventSlim();
		using var mayLeave = new ManualResetEventSlim();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Busy")
			.Main(main => main
				.Execute(state => {
					hasEntered.Set();
					mayLeave.Wait(Limit);
					state.Log.Add("step");
				})
				.Delay(_ => TimeSpan.FromHours(1))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => state.Log.Add("trigger"))
			)
			.Build();
		await using var run = new OrchestratorRun(folder, definition, SampleWorkflows.Looping());
		var orchestrator = run.Orchestrator;
		orchestrator.StartWorkflow("Busy", new TestState(), out var busy);
		Assert.That(hasEntered.Wait(Limit), Is.True);

		// Another instance goes through its whole life meanwhile
		orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out var other);
		await run.WhenAtStepAsync(other, 2);
		Assert.That(await orchestrator.FireTriggerAsync(other, TestTrigger.Poke), Is.True);
		Assert.That(await orchestrator.ReadStateAsync<TestState, int>(other, state => state.Count), Is.EqualTo(1));

		// The busy one can be described and listed, as it was before its step
		Assert.That((await orchestrator.GetWorkflowInfoAsync(busy)).Step, Is.EqualTo(1));
		Assert.That((await orchestrator.GetWorkflowsAsync(WorkflowStatus.Active)).Select(info => info.ID), Is.EqualTo(new[] { busy, other }));
		Assert.That(await orchestrator.TerminateWorkflowAsync(other), Is.True);

		// A trigger and a reader of its state wait until the step has ended, and then see what it stored
		var trigger = Task.Run(() => orchestrator.FireTriggerAsync(busy, TestTrigger.Poke));
		var reader = Task.Run(() => orchestrator.ReadStateAsync<TestState, string>(busy, state => state.Log.FirstOrDefault()));
		Assert.That(Task.WaitAny(new Task[] { trigger, reader }, 300), Is.EqualTo(-1));

		// The busy one is still described at once while they wait in its line
		Assert.That((await orchestrator.GetWorkflowInfoAsync(busy).WaitAsync(TimeSpan.FromSeconds(5))).Step, Is.EqualTo(1));
		mayLeave.Set();
		Assert.That(await trigger.WaitAsync(Limit), Is.True);
		Assert.That(await reader.WaitAsync(Limit), Is.EqualTo("step"));
		Assert.That(await orchestrator.ReadStateAsync<TestState, string>(busy, state => string.Join(",", state.Log)), Is.EqualTo("step,trigger"));
	}

	/// <summary>As many instances run their steps at the same time as the orchestrator allows, and no more.</summary>
	[Test]
	public async Task MaxConcurrentInstances_IsHowManyStepsRunAtOnce([Values(1, 3)] int limit) {
		// Every step waits until as many as allowed run beside it
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		using var isFull = new ManualResetEventSlim();
		var inside = 0;
		var most = 0;
		var gate = new object();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Crowded")
			.Main(main => main
				.Execute(async _ => {
					lock (gate) {
						most = Math.Max(most, ++inside);
						if (inside == limit)
							isFull.Set();
					}
					Assert.That(isFull.Wait(Limit), Is.True);
					await Task.Delay(20);
					lock (gate)
						inside--;
				})
			)
			.Build();
		var orchestrator = OrchestratorRun.Create(folder, definition);
		orchestrator.MaxConcurrentInstances = limit;
		await using var run = new OrchestratorRun(orchestrator);

		// Ten instances that are due together never exceed the limit
		var ids = new Guid[10];
		for (var index = 0; index < ids.Length; index++)
			orchestrator.StartWorkflow("Crowded", new TestState(), out ids[index]);
		foreach (var id in ids)
			await run.WhenAsync(id, WorkflowStatus.Completed);
		Assert.That(most, Is.EqualTo(limit));
	}

	/// <summary>The number of instances that run at the same time is at least one, and by default that of the processors or four.</summary>
	[Test]
	public void MaxConcurrentInstances_HasADefaultAndALowerBound() {
		var orchestrator = new WorkflowOrchestrator(new GuidFileStore("unused"));
		Assert.That(orchestrator.MaxConcurrentInstances, Is.EqualTo(Math.Max(Environment.ProcessorCount, 4)));
		Assert.That(() => orchestrator.MaxConcurrentInstances = 0, Throws.InstanceOf<ArgumentException>());
	}

	/// <summary>
	/// Instances that are started from several threads while the orchestrator reads its folder are neither lost nor run twice, and each is
	/// announced as new before anything else is announced of it.
	/// </summary>
	[Test]
	public async Task StartsDuringTheStartUp_AllRunOnce() {
		// A folder that takes the start some time to read
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var orchestrator = OrchestratorRun.Create(folder, SampleWorkflows.Looping());
		for (var index = 0; index < 200; index++)
			orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out _);

		// Four threads start instances of two steps, from before the next orchestrator runs until after it has started
		var steps = 0;
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Quick")
			.Main(main => main
				.Execute(_ => {
					Interlocked.Increment(ref steps);
				})
				.Execute(_ => {
					Interlocked.Increment(ref steps);
				})
			)
			.Build();
		var next = OrchestratorRun.Create(folder, SampleWorkflows.Looping(), definition);
		var starting = Enumerable
			.Range(0, 4)
			.Select(_ => Task.Run(() => {
				var ids = new List<Guid>();
				while (!next.Started.IsCompleted || ids.Count < 25) {
					next.StartWorkflow("Quick", new TestState(), out var id);
					ids.Add(id);
				}
				return ids;
			}))
			.ToArray();
		await using var run = new OrchestratorRun(next);

		// Every one of them completes
		var started = (await Task.WhenAll(starting).WaitAsync(Limit)).SelectMany(ids => ids).ToArray();
		foreach (var id in started) {
			await run.WhenAsync(id, WorkflowStatus.Completed);
			Assert.That(run.Steps(id), Is.EqualTo(new[] { WorkflowBuilder.RootStep, 1, 2, WorkflowBuilder.EndStep }));
		}
		Assert.That(steps, Is.EqualTo(2 * started.Length));
		Assert.That(await next.GetWorkflowsAsync(WorkflowStatus.Active), Has.Length.EqualTo(200));
	}

	/// <summary>A stop lets the step in progress commit and begins nothing new. What was due then runs at the next start.</summary>
	[Test]
	public async Task Shutdown_LetsTheStepInProgressCommit_AndLeavesTheRestToTheNextStart() {
		// One instance at a time, with one in its step and another one that is due after it
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		using var hasEntered = new ManualResetEventSlim();
		using var mayLeave = new ManualResetEventSlim();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Stopped")
			.Main(main => main
				.Execute(state => {
					hasEntered.Set();
					mayLeave.Wait(Limit);
					state.Log.Add("first");
				})
				.Execute(state => state.Log.Add("second"))
			)
			.Build();
		var orchestrator = OrchestratorRun.Create(folder, definition, SampleWorkflows.Other());
		orchestrator.MaxConcurrentInstances = 1;
		var run = new OrchestratorRun(orchestrator);
		orchestrator.StartWorkflow("Stopped", new TestState(), out var busy);
		Assert.That(hasEntered.Wait(Limit), Is.True);
		orchestrator.StartWorkflow("Other", new OtherState(), out var queued);

		// The run ends when the step has ended
		orchestrator.NotifyShutdown();
		Assert.That(run.Running.Wait(200), Is.False);
		mayLeave.Set();
		await run.DisposeAsync();
		Assert.That(run.Steps(busy).Last(), Is.EqualTo(2));
		Assert.That(run.Steps(queued), Is.EqualTo(new[] { WorkflowBuilder.RootStep }));

		// The next start has the step's work and runs both instances on
		hasEntered.Reset();
		await using var later = new OrchestratorRun(folder, definition, SampleWorkflows.Other());
		await later.WhenAsync(busy, WorkflowStatus.Completed);
		await later.WhenAsync(queued, WorkflowStatus.Completed);
		Assert.That(hasEntered.IsSet, Is.False, "The committed step ran a second time");
	}

	/// <summary>A WorkflowChanged handler runs after its unit of work has ended, so it can ask about the instance and fire triggers at it.</summary>
	[Test]
	public async Task WorkflowChangedHandler_CanCallTheOrchestrator() {
		// A handler that ends an instance as soon as it sleeps, and another one that throws. A handler is synchronous, so it waits for its calls.
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var orchestrator = OrchestratorRun.Create(folder, SampleWorkflows.Looping());
		var seen = new List<int?>();
		orchestrator.WorkflowChanged += (id, _, step) => {
			if (step != 2)
				return;
			seen.Add(orchestrator.GetWorkflowInfoAsync(id).GetAwaiter().GetResult()?.Step);
			orchestrator.FireTriggerAsync(id, TestTrigger.Stop).GetAwaiter().GetResult();
		};
		await using var run = new OrchestratorRun(orchestrator);
		orchestrator.WorkflowChanged += (_, _, _) => throw new FormatException("A handler's fault");

		// The instance completes
		orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out var instance);
		await run.WhenAsync(instance, WorkflowStatus.Completed);
		Assert.That(seen, Is.EqualTo(new int?[] { 2 }));
	}

	/// <summary>
	/// An instance's next step waits for the handlers of what happened to the instance before, also when that was a trigger and the instance
	/// falls due while they run.
	/// </summary>
	[Test]
	public async Task NextStep_WaitsForTheHandlersOfATrigger() {
		// An instance that sleeps for a moment, and a handler that is still busy with its trigger when the sleep is over
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var log = new SynchronizedList<string>();
		var isHandled = 0;
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Handled")
			.Main(main => main
				.Delay(_ => TimeSpan.FromSeconds(1))
				.Execute(_ => log.Add("step"))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(_ => log.Add("trigger"))
			)
			.Build();

		// The instance's arrival at the Delay is held until the handler of the trigger runs, so a slow machine cannot let it wake before the
		// trigger. It falls due while that handler is busy.
		var orchestrator = OrchestratorRun.Create(folder, definition);
		OrchestratorRun.StepHold asleep = null;
		orchestrator.WorkflowChanged += (_, _, _) => {
			if (log.LastOrDefault() != "trigger" || Interlocked.Exchange(ref isHandled, 1) != 0)
				return;
			asleep.Dispose();
			Thread.Sleep(2000);
			log.Add("handler");
		};
		await using var run = new OrchestratorRun(orchestrator);
		Guid id;
		using (asleep = run.HoldWhen((_, status, step) => status == WorkflowStatus.Active && step == 1)) {
			orchestrator.StartWorkflow("Handled", new TestState(), out id);
			await asleep.Reached;

			// The step follows the handler, and the instance runs to its end
			Assert.That(await orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Is.True);
		}
		await run.WhenAsync(id, WorkflowStatus.Completed);
		Assert.That(log, Is.EqualTo(new[] { "trigger", "handler", "step" }));
	}

	/// <summary>
	/// Work that a step or a trigger block did not await goes on after the unit of work has ended. It ends nothing, and an instance it starts
	/// by then is a start of its own.
	/// </summary>
	[Test]
	public async Task WorkLeftRunning_GoesOnAfterTheUnitOfWork([Values] bool byATrigger) {
		// A workflow that leaves work running which starts an instance once the test lets it
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		WorkflowOrchestrator orchestrator = null;
		var mayGoOn = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		Task<Guid> left = null;
		Func<Task<Guid>> leave = async () => {
			await mayGoOn.Task;
			orchestrator.StartWorkflow("Other", new OtherState(), out var id);
			return id;
		};
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Leaving")
			.Main(main => main
				.Execute(_ => {
					if (!byATrigger)
						left = leave();
				})
				.Delay(_ => TimeSpan.FromHours(1))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(_ => {
					if (byATrigger)
						left = leave();
				})
			)
			.Build();
		await using var run = new OrchestratorRun(folder, definition, SampleWorkflows.Other());
		orchestrator = run.Orchestrator;
		orchestrator.StartWorkflow("Leaving", new TestState(), out var parent);
		await run.WhenAtStepAsync(parent, 2);
		Assert.That(await orchestrator.FireTriggerAsync(parent, TestTrigger.Poke), Is.True);

		// The unit has ended, and the work it left starts an instance that runs
		mayGoOn.SetResult(true);
		var child = await left.WaitAsync(Limit);
		await run.WhenAsync(child, WorkflowStatus.Completed);
	}

	/// <summary>
	/// A trigger block runs without what the flow of its caller carries, such as a database session, and the steps run without what the caller of
	/// RunAsync carried.
	/// </summary>
	[Test]
	public async Task StepsAndTriggerBlocks_RunWithoutTheCallersFlow() {
		// A step and a trigger block that note what they find of the caller's flow, before and after an await
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var carried = new AsyncLocal<string> { Value = "the caller's" };
		var found = new List<string>();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Noting")
			.Main(main => main
				.Execute(_ => found.Add(carried.Value))
				.Delay(_ => TimeSpan.FromHours(1))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(async _ => {
					found.Add(carried.Value);
					await Task.Delay(20);
					found.Add(carried.Value);
				})
			)
			.Build();
		await using var run = new OrchestratorRun(folder, definition);
		run.Orchestrator.StartWorkflow("Noting", new TestState(), out var id);
		await run.WhenAtStepAsync(id, 2);
		Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Is.True);

		// Neither found anything, and the caller still has what it carried
		Assert.That(found, Is.EqualTo(new string[] { null, null, null }));
		Assert.That(carried.Value, Is.EqualTo("the caller's"));
	}

	/// <summary>A trigger block that ends as cancelled fails its caller like any other exception, and the instance is free again.</summary>
	[Test]
	public async Task CancelledTriggerBlock_IsReportedToTheCaller() {
		// A block that is cancelled the first time
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var isCancelled = true;
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Cancelled")
			.Main(main => main
				.Delay(_ => TimeSpan.FromHours(1))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(async _ => {
					await Task.Yield();
					if (isCancelled)
						throw new OperationCanceledException();
				})
			)
			.Build();
		await using var run = new OrchestratorRun(folder, definition);
		run.Orchestrator.StartWorkflow("Cancelled", new TestState(), out var id);
		await run.WhenAtStepAsync(id, 1);

		// The wait is bounded, because a caller that was not told would wait for ever
		Assert.That(
			async () => await Task.Run(() => run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke)).WaitAsync(Limit),
			Throws.InstanceOf<OperationCanceledException>()
		);
		isCancelled = false;
		Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Is.True);
	}
}
