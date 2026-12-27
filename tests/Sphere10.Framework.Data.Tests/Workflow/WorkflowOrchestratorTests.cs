// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Data;
using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>
/// Runs workflows on an orchestrator over a folder: starts, steps, triggers, failures with their rollback, the schedule, and what is left
/// in the folder afterwards. <see cref="WorkflowStoreTests"/> has the files themselves and <see cref="WorkflowConcurrencyTests"/> what
/// happens at the same time.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class WorkflowOrchestratorTests {

	/// <summary>A started instance runs every step in order, is deleted at its end and leaves nothing but the empty schedule behind.</summary>
	[Test]
	public async Task StartedWorkflow_RunsToItsEnd_AndLeavesNothingBehind() {
		// A workflow of three steps over a new folder
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var log = new List<string>();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Three")
			.Main(main => main
				.Execute(_ => log.Add("a"))
				.Execute(_ => log.Add("b"))
				.Execute(_ => log.Add("c"))
			)
			.Build();

		// The instance completes and is gone
		await using (var run = new OrchestratorRun(folder, definition)) {
			run.Orchestrator.StartWorkflow("Three", new TestState(), out var id);
			await run.WhenAsync(id, WorkflowStatus.Completed);
			Assert.That(log, Is.EqualTo(new[] { "a", "b", "c" }));
			Assert.That(await run.Orchestrator.GetWorkflowInfoAsync(id), Is.Null);
		}
		Assert.That(Directory.GetFileSystemEntries(folder).Select(Path.GetFileName), Is.EqualTo(new[] { "scheduler.db" }));
	}

	/// <summary>A start by trigger finds the workflow through its OnTrigger blocks and records the trigger.</summary>
	[Test]
	public async Task StartByTrigger_FindsTheWorkflow_AndRecordsTheTrigger() {
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		await using var run = new OrchestratorRun(folder, SampleWorkflows.Looping());
		var handle = run.Orchestrator.StartWorkflow(TestTrigger.Poke, new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out var id);
		var info = await run.Orchestrator.GetWorkflowInfoAsync(id);
		Assert.That(handle.ID, Is.EqualTo(id));
		Assert.That(info.WorkflowName, Is.EqualTo("Looping"));
		Assert.That(info.StartTrigger, Is.EqualTo("TestTrigger.Poke"));
		Assert.That(info.Status, Is.EqualTo(WorkflowStatus.Active));
	}

	/// <summary>A start names a workflow that was added and brings a state of its class.</summary>
	[Test]
	public async Task Start_OfAnUnknownWorkflowOrWithAnotherState_Throws() {
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		await using var run = new OrchestratorRun(folder, SampleWorkflows.Looping());
		Assert.That(() => run.Orchestrator.StartWorkflow("Nothing", new TestState(), out _), Throws.ArgumentException);
		Assert.That(() => run.Orchestrator.StartWorkflow("Looping", new OtherState(), out _), Throws.ArgumentException);
		Assert.That(() => run.Orchestrator.StartWorkflow(WorkflowStatus.Active, new TestState(), out _), Throws.ArgumentException);
	}

	/// <summary>Of several versions of a workflow, a start takes the latest.</summary>
	[Test]
	public async Task StartByName_StartsTheLatestVersion() {
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var first = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Versioned")
			.Main(main => main
				.Delay(state => state.Wait)
			)
			.Build();
		var second = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Versioned")
			.WithVersion(2)
			.Main(main => main
				.Delay(state => state.Wait)
				.Execute(state => state.Log.Add("second"))
			)
			.Build();
		await using var run = new OrchestratorRun(folder, second, first);
		run.Orchestrator.StartWorkflow("Versioned", new TestState { Wait = TimeSpan.FromHours(1) }, out var id);
		Assert.That((await run.Orchestrator.GetWorkflowInfoAsync(id)).WorkflowVersion, Is.EqualTo(2));
	}

	/// <summary>The order in which workflows are added does not change the layout of the store.</summary>
	[Test]
	public async Task WorkflowsAddedInAnotherOrder_OpenTheSameStore() {
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		Guid id;
		await using (var first = new OrchestratorRun(folder, SampleWorkflows.Sleeper(), SampleWorkflows.Other())) {
			first.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromHours(1) }, out id);
			await first.WhenAtStepAsync(id, 2);
		}
		await using var second = new OrchestratorRun(folder, SampleWorkflows.Other(), SampleWorkflows.Sleeper());
		Assert.That((await second.Orchestrator.GetWorkflowInfoAsync(id)).Step, Is.EqualTo(2));
	}

	/// <summary>A step that asks to run again at a time gives that time as UTC, whatever kind of time it was given.</summary>
	[Test]
	public void RunAgainAt_TakesItsTimeAsUtc() {
		var local = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Local);
		var plain = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Unspecified);
		Assert.That(StepResult.RunAgainAt(local).Time, Is.EqualTo(local.ToUniversalTime()));
		Assert.That(StepResult.RunAgainAt(local).Time?.Kind, Is.EqualTo(DateTimeKind.Utc));
		Assert.That(StepResult.RunAgainAt(plain).Time?.Ticks, Is.EqualTo(plain.Ticks));
		Assert.That(StepResult.RunAgainAt(plain).Time?.Kind, Is.EqualTo(DateTimeKind.Utc));
	}

	/// <summary>An instance that sleeps in a Delay is woken when the time has come, and not before.</summary>
	[Test]
	public async Task Delay_WakesTheInstance_WhenItsTimeHasCome() {
		// An instance that sleeps for a third of a second
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		await using var run = new OrchestratorRun(folder, SampleWorkflows.Sleeper());
		var started = DateTime.UtcNow;
		run.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromMilliseconds(300) }, out var id);

		// It rests at the Delay, due in the future, and then completes
		await run.WhenAtStepAsync(id, 2);
		Assert.That((await run.Orchestrator.GetWorkflowInfoAsync(id))?.DueTime, Is.Null.Or.GreaterThan(started));
		await run.WhenAsync(id, WorkflowStatus.Completed);
		Assert.That(DateTime.UtcNow - started, Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(280)));

		// Sleeping cost no unit of work: the start, the arrival, the first step and the wake-up are all there were before the last step
		Assert.That(run.Count(id, WorkflowStatus.Active), Is.EqualTo(4));
	}

	/// <summary>
	/// Many instances can be inside an awaiting step at the same time, because a step that awaits occupies no thread. The thread pool would
	/// need minutes to give each of them one. Their files stay open meanwhile, and each step's changes are stored when it ends.
	/// </summary>
	[Test]
	public async Task AwaitingSteps_OccupyNoThreads() {
		// Every step waits until all of them have begun
		const int Instances = 300;
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var inside = 0;
		var isFull = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Awaiting")
			.Main(main => main
				.Execute(async state => {
					state.Count++;
					if (Interlocked.Increment(ref inside) == Instances)
						isFull.SetResult();
					await isFull.Task;
					state.Count++;
				})
				.Delay(_ => TimeSpan.FromHours(1))
			)
			.Build();
		var orchestrator = OrchestratorRun.Create(folder, definition);
		orchestrator.MaxConcurrentInstances = Instances;
		await using var run = new OrchestratorRun(orchestrator);
		var ids = new Guid[Instances];
		for (var index = 0; index < Instances; index++)
			orchestrator.StartWorkflow("Awaiting", new TestState(), out ids[index]);

		// They all get there, and what each did before and after its wait is stored
		await isFull.Task.WaitAsync(TimeSpan.FromSeconds(30));
		foreach (var id in ids)
			await run.WhenAtStepAsync(id, 2);
		Assert.That(await orchestrator.ReadStateAsync<TestState, int>(ids[0], state => state.Count), Is.EqualTo(2));
	}

	/// <summary>
	/// The orchestrator uses neither the thread nor the synchronization context of its caller, so a user interface can run one, and can even
	/// block on a call without waiting for itself.
	/// </summary>
	[Test]
	public void Caller_KeepsItsThreadAndItsContext() {
		// A thread with a context that runs nothing, as a thread that blocks does
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var context = new DeadContext();
		Exception failure = null;
		var contexts = new List<SynchronizationContext>();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Noting")
			.Main(main => main
				.Execute(_ => contexts.Add(SynchronizationContext.Current))
				.Delay(_ => TimeSpan.FromHours(1))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(_ => contexts.Add(SynchronizationContext.Current))
			)
			.Build();
		var thread = new Thread(() => {
			SynchronizationContext.SetSynchronizationContext(context);
			try {
				// Every call is made while the orchestrator starts or runs, and the thread blocks on each
				var run = new OrchestratorRun(folder, definition);
				run.Orchestrator.StartWorkflow("Noting", new TestState(), out var id);
				run.WhenAtStepAsync(id, 2).GetAwaiter().GetResult();
				Assert.That(run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke).GetAwaiter().GetResult(), Is.True);
				Assert.That(run.Orchestrator.GetWorkflowInfoAsync(id).GetAwaiter().GetResult().Step, Is.EqualTo(2));
				Assert.That(run.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Active).GetAwaiter().GetResult(), Has.Length.EqualTo(1));
				Assert.That(run.Orchestrator.ReadStateAsync<TestState, int>(id, state => state.Count).GetAwaiter().GetResult(), Is.EqualTo(0));
				Assert.That(() => run.Orchestrator.ResumeWorkflowAsync(id).GetAwaiter().GetResult(), Throws.InvalidOperationException);
				Assert.That(run.Orchestrator.TerminateWorkflowAsync(id).GetAwaiter().GetResult(), Is.True);
				run.Orchestrator.NotifyShutdown();
				run.Running.GetAwaiter().GetResult();
			} catch (Exception error) {
				failure = error;
			}
		}) { IsBackground = true };
		thread.Start();

		// Nothing was posted to the caller's context, and no code of the workflow saw it
		Assert.That(thread.Join(TimeSpan.FromSeconds(30)), Is.True, "The caller waits for itself");
		Assert.That(failure, Is.Null);
		Assert.That(context.Posted, Is.EqualTo(0));
		Assert.That(contexts, Is.EqualTo(new SynchronizationContext[] { null, null }));
	}

	/// <summary>A trigger runs its block in a transaction, and the instance stays where it was until a trigger ends its loop.</summary>
	[Test]
	public async Task FireTrigger_RunsTheBlock_AndTheLoopEndsWhenItsConditionDoes() {
		// An instance asleep in a loop
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		await using var run = new OrchestratorRun(folder, SampleWorkflows.Looping());
		var handle = run.Orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out var id);
		await run.WhenAtStepAsync(id, 2);

		// Poke counts and changes nothing else. A trigger the workflow has no block for is not accepted.
		Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Is.True);
		Assert.That(await handle.FireTriggerAsync(TestTrigger.Poke), Is.True);
		Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Unknown), Is.False);
		Assert.That(await run.Orchestrator.ReadStateAsync<TestState, int>(id, state => state.Count), Is.EqualTo(2));
		Assert.That((await run.Orchestrator.GetWorkflowInfoAsync(id)).Step, Is.EqualTo(2));

		// Stop ends the loop's condition, so the instance leaves its Delay and completes without waiting the hour
		Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Stop), Is.True);
		await run.WhenAsync(id, WorkflowStatus.Completed);
		Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Is.False);
	}

	/// <summary>A trigger at an instance that does not exist is not accepted.</summary>
	[Test]
	public async Task FireTrigger_AtAnUnknownInstance_ReturnsFalse() {
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		await using var run = new OrchestratorRun(folder, SampleWorkflows.Looping());
		Assert.That(await run.Orchestrator.FireTriggerAsync(Guid.NewGuid(), TestTrigger.Poke), Is.False);
		Assert.That(await run.Orchestrator.GetWorkflow(Guid.NewGuid()).FireTriggerAsync(TestTrigger.Poke), Is.False);
	}

	/// <summary>A trigger block that throws is rolled back as a whole, and its exception reaches the caller of FireTrigger.</summary>
	[Test]
	public async Task ThrowingTriggerBlock_IsRolledBack_AndReportedToTheCaller() {
		// A block that changes the state and then throws
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Throwing")
			.Main(main => main
				.Delay(state => state.Wait)
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => {
					state.Count = 7;
					if (state.Active)
						throw new FormatException("broken");
				})
			)
			.Build();
		await using var run = new OrchestratorRun(folder, definition);
		run.Orchestrator.StartWorkflow("Throwing", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out var id);
		await run.WhenAtStepAsync(id, 1);

		// The caller gets the exception, and the stored state is as it was
		Assert.That(() => run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Throws.TypeOf<FormatException>());
		Assert.That(await run.Orchestrator.ReadStateAsync<TestState, int>(id, state => state.Count), Is.EqualTo(0));
		Assert.That((await run.Orchestrator.GetWorkflowInfoAsync(id)).Status, Is.EqualTo(WorkflowStatus.Active));
	}

	/// <summary>A step that throws is rolled back, and the instance is suspended with the error in its history.</summary>
	[Test]
	public async Task ThrowingStep_IsRolledBack_AndSuspendsTheInstance() {
		// The second step changes the state and throws
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var broken = true;
		var definition = SampleWorkflows.Failing(() => broken, null);
		Guid id;
		await using (var run = new OrchestratorRun(folder, definition)) {
			run.Orchestrator.StartWorkflow("Failing", new TestState(), out id);
			await run.WhenAsync(id, WorkflowStatus.Suspended);

			// What the first step stored is there, what the failed step changed is not, and the instance is never due
			var info = await run.Orchestrator.GetWorkflowInfoAsync(id);
			Assert.That(await run.Orchestrator.ReadStateAsync<TestState, int>(id, state => state.Count), Is.EqualTo(5));
			Assert.That(info.Step, Is.EqualTo(2));
			Assert.That(info.Attempt, Is.EqualTo(1));
			Assert.That(info.DueTime, Is.Null);
			Assert.That(info.History.Last().Kind, Is.EqualTo(WorkflowHistoryKind.Error));
			Assert.That(info.History.Last().Detail, Does.Contain("broken"));
			Assert.That((await run.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Suspended)).Select(found => found.ID), Is.EqualTo(new[] { id }));
		}

		// A suspended instance survives a restart, is counted in the start-up report and runs on when it is resumed
		await using var second = new OrchestratorRun(folder, definition);
		broken = false;
		await second.Orchestrator.ResumeWorkflowAsync(id);
		await second.WhenAsync(id, WorkflowStatus.Completed);
		Assert.That(second.Orchestrator.StartupReport.SuspendedInstances, Is.EqualTo(1));
		Assert.That(second.Orchestrator.StartupReport.ActiveInstances, Is.EqualTo(0));
	}

	/// <summary>An error handler that asks for a retry has the step executed again after its interval.</summary>
	[Test]
	public async Task OnErrorRetry_ExecutesTheStepAgain() {
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var attempts = 0;
		var definition = SampleWorkflows.Failing(() => ++attempts < 3, _ => WorkflowErrorAction.RetryAfter(TimeSpan.FromMilliseconds(50)));
		await using var run = new OrchestratorRun(folder, definition);
		run.Orchestrator.StartWorkflow("Failing", new TestState(), out var id);
		await run.WhenAsync(id, WorkflowStatus.Completed);
		Assert.That(attempts, Is.EqualTo(3));
	}

	/// <summary>An error handler that asks to terminate has the instance deleted.</summary>
	[Test]
	public async Task OnErrorTerminate_DeletesTheInstance() {
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var definition = SampleWorkflows.Failing(() => true, _ => WorkflowErrorAction.Terminate);
		await using (var run = new OrchestratorRun(folder, definition)) {
			run.Orchestrator.StartWorkflow("Failing", new TestState(), out var id);
			await run.WhenAsync(id, WorkflowStatus.Terminated);
			Assert.That(await run.Orchestrator.GetWorkflowInfoAsync(id), Is.Null);
		}
		Assert.That(Directory.GetFileSystemEntries(folder).Select(Path.GetFileName), Is.EqualTo(new[] { "scheduler.db" }));
	}

	/// <summary>
	/// TerminateWorkflow deletes a sleeping instance and takes it off the schedule. The instance's arrival at its Delay is held until it is
	/// terminated, so a slow machine cannot let it wake first.
	/// </summary>
	[Test]
	public async Task TerminateWorkflow_DeletesASleepingInstance() {
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var definition = SampleWorkflows.Sleeper();
		await using (var run = new OrchestratorRun(folder, definition)) {
			Guid id;
			using (var asleep = run.HoldWhen((_, status, step) => status == WorkflowStatus.Active && step == 2)) {
				run.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromMilliseconds(400) }, out id);
				Assert.That(await asleep.Reached, Is.EqualTo(id));
				Assert.That(await run.Orchestrator.TerminateWorkflowAsync(id), Is.True);
			}
			Assert.That(await run.Orchestrator.TerminateWorkflowAsync(id), Is.False);
			Assert.That(await run.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Active), Is.Empty);

			// Nothing happens when the instance would have been due
			await Task.Delay(600);
			Assert.That(run.Count(id, WorkflowStatus.Completed), Is.EqualTo(0));
		}
		Assert.That(Directory.GetFileSystemEntries(folder).Select(Path.GetFileName), Is.EqualTo(new[] { "scheduler.db" }));
	}

	/// <summary>A workflow a step starts is stored with the step, and runs after the step has committed.</summary>
	[Test]
	public async Task StartInsideAStep_IsStoredWithTheStep(
		[Values("its beginning", "after an await", "a worker the step awaits", "a worker the step waits for")] string from
	) {
		// A parent whose step starts a child, from where the case names
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var log = new List<string>();
		var childID = Guid.Empty;
		WorkflowOrchestrator orchestrator = null;
		var child = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Child")
			.Main(main => main
				.Execute(_ => log.Add("child"))
			)
			.Build();
		var parent = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Parent")
			.Main(main => main
				.Execute(async state => {
					if (from == "after an await")
						await Task.Delay(20);
					if (from == "a worker the step awaits")
						await Task.Run(() => orchestrator.StartWorkflow("Child", new TestState(), out childID));
					else if (from == "a worker the step waits for")
						Task.Run(() => orchestrator.StartWorkflow("Child", new TestState(), out childID)).Wait();
					else
						orchestrator.StartWorkflow("Child", new TestState(), out childID);
					if (state.Active)
						throw new FormatException("broken");
				})
			)
			.Build();
		await using var run = new OrchestratorRun(folder, child, parent);
		orchestrator = run.Orchestrator;

		// A parent whose step succeeds has its child run
		orchestrator.StartWorkflow("Parent", new TestState(), out var parentID);
		await run.WhenAsync(parentID, WorkflowStatus.Completed);
		await run.WhenAsync((changed, status, _) => changed == childID && status == WorkflowStatus.Completed);
		Assert.That(log, Is.EqualTo(new[] { "child" }));

		// A parent whose step fails takes the child it started with it
		orchestrator.StartWorkflow("Parent", new TestState { Active = true }, out var failedID);
		await run.WhenAsync(failedID, WorkflowStatus.Suspended);
		Assert.That(await orchestrator.GetWorkflowInfoAsync(childID), Is.Null);
		Assert.That(run.Count(childID, WorkflowStatus.Active), Is.EqualTo(0));
		Assert.That(await orchestrator.GetWorkflowsAsync(WorkflowStatus.Active), Is.Empty);
		Assert.That(log, Is.EqualTo(new[] { "child" }));
	}

	/// <summary>A start made by a WorkflowChanged handler, which runs after the commit, is a unit of work of its own.</summary>
	[Test]
	public async Task StartInAWorkflowChangedHandler_IsAUnitOfItsOwn() {
		// A handler that starts a second instance when the first has completed
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var log = new List<string>();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Chained")
			.Main(main => main
				.Execute(state => log.Add(state.Log.Count == 0 ? "first" : "second"))
			)
			.Build();
		await using var run = new OrchestratorRun(folder, definition);
		var orchestrator = run.Orchestrator;
		var firstID = Guid.Empty;
		var secondID = Guid.Empty;
		orchestrator.WorkflowChanged += (id, status, _) => {
			if (id == firstID && status == WorkflowStatus.Completed)
				orchestrator.StartWorkflow("Chained", new TestState { Log = { "chained" } }, out secondID);
		};

		// The second instance is stored by the handler's own start and runs to its end
		orchestrator.StartWorkflow("Chained", new TestState(), out firstID);
		await run.WhenAsync((changed, status, _) => changed == secondID && status == WorkflowStatus.Completed);
		Assert.That(log, Is.EqualTo(new[] { "first", "second" }));
	}

	/// <summary>
	/// A call that can wait for an instance is refused inside a step, wherever the step's work is by then, because it could wait for the step's
	/// own end.
	/// </summary>
	[Test]
	public async Task WaitingCallInsideAStep_IsRefused(
		[Values("its beginning", "after an await", "a worker the step awaits")] string from
	) {
		// A step that fires a trigger, or asks about an instance from a worker
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		WorkflowOrchestrator orchestrator = null;
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Calling")
			.Main(main => main
				.Execute(async _ => {
					if (from == "after an await")
						await Task.Delay(20);
					if (from == "a worker the step awaits")
						await Task.Run(() => orchestrator.GetWorkflowInfoAsync(Guid.NewGuid()));
					else
						await orchestrator.FireTriggerAsync(Guid.NewGuid(), TestTrigger.Poke);
				})
			)
			.Build();
		await using var run = new OrchestratorRun(folder, definition);
		orchestrator = run.Orchestrator;

		// The step fails with the refusal instead of waiting for ever
		orchestrator.StartWorkflow("Calling", new TestState(), out var id);
		await run.WhenAsync(id, WorkflowStatus.Suspended);
		Assert.That((await orchestrator.GetWorkflowInfoAsync(id)).History.Last().Detail, Does.Contain("cannot be made from a step"));
	}

	/// <summary>A sleeping instance is put on the schedule again at the next start and wakes on time.</summary>
	[Test]
	public async Task SleepingInstance_SurvivesARestart_AndWakes() {
		// An instance that went to sleep before the orchestrator stopped. The orchestrator stops as the instance arrives at its Delay, so a
		// slow machine cannot let it wake before the restart.
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var definition = SampleWorkflows.Sleeper();
		Guid id;
		await using (var first = new OrchestratorRun(folder, definition)) {
			first.ShutDownWhen((_, status, step) => status == WorkflowStatus.Active && step == 2);
			first.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromSeconds(1) }, out id);
			await first.WhenAtStepAsync(id, 2);
		}

		// The next orchestrator schedules and completes it. Its start gives the report to whoever waits for it.
		await using var second = new OrchestratorRun(folder, definition);
		Assert.That(await second.Orchestrator.Started.WaitAsync(TimeSpan.FromSeconds(30)), Is.SameAs(second.Orchestrator.StartupReport));
		await second.WhenAsync(id, WorkflowStatus.Completed);
		Assert.That(second.Orchestrator.StartupReport.ActiveInstances, Is.EqualTo(1));
		Assert.That(second.Orchestrator.StartupReport.SuspendedInstances, Is.EqualTo(0));
		Assert.That(second.Orchestrator.StartupReport.UnreadableInstances, Is.Empty);
	}

	/// <summary>ImportFrom copies the instances of another folder into a new one, where they continue, also with another state class.</summary>
	[Test]
	public async Task ImportFrom_CopiesInstancesIntoANewFolder([Values] bool convertState) {
		// A folder with an instance that sleeps for a second, one that sleeps for an hour and a suspended one. The one that sleeps for a second
		// goes to sleep last, and the orchestrator stops as it arrives at its Delay, so a slow machine cannot let it wake before the copy.
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var broken = true;
		Guid sleeping, resting, suspended;
		await using (var first = new OrchestratorRun(folder, SampleWorkflows.Sleeper(), SampleWorkflows.Failing(() => broken, null))) {
			first.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromHours(1), Count = 4 }, out resting);
			first.Orchestrator.StartWorkflow("Failing", new TestState(), out suspended);
			await first.WhenAtStepAsync(resting, 2);
			await first.WhenAsync(suspended, WorkflowStatus.Suspended);
			first.ShutDownWhen((id, status, step) => id != resting && id != suspended && status == WorkflowStatus.Active && step == 2);
			first.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromSeconds(1), Count = 3 }, out sleeping);
			await first.WhenAtStepAsync(sleeping, 2);
		}

		// The next build has one more workflow, and with a converter its Sleeper workflow has changed its state class
		var next = Path.Combine(Path.GetDirectoryName(folder), "next");
		var after = new List<string>();
		var sleeper = convertState
			? WorkflowBuilder
				.CreateBuilder<OtherState>()
				.WithName("Sleeper")
				.Main(main => main
					.Execute(state => after.Add("before"))
					.Delay(state => TimeSpan.FromSeconds(1))
					.Execute(state => after.Add($"{state.Text} {state.Number}"))
				)
				.Build()
			: (WorkflowDefinitionBase)SampleWorkflows.Sleeper();
		var target = OrchestratorRun.Create(next, sleeper, SampleWorkflows.Failing(() => broken, null), SampleWorkflows.Other());
		var source = OrchestratorRun.Create(folder, SampleWorkflows.Sleeper(), SampleWorkflows.Failing(() => broken, null));
		Func<object, object> converter = convertState
			? state => state is TestState { Wait.Ticks: > 0 } old ? new OtherState { Text = "converted", Number = old.Count } : state
			: null;
		Assert.That(target.ImportFrom(source, converter), Is.EqualTo(3));

		// The copy can be repeated after an interruption. It writes an incomplete file again and leaves out what is already there.
		using (var files = new GuidFileStore(next))
			File.WriteAllBytes(files.GetFilePath(resting), Array.Empty<byte>());
		Assert.That(target.ImportFrom(source, converter), Is.EqualTo(1));
		Assert.That(target.ImportFrom(source, converter), Is.EqualTo(0));

		// The new folder has every instance under its ID and where it was. The instance that sleeps for an hour shows the copied position,
		// because the other one may be due by the time the new orchestrator runs.
		target.WorkflowChanged += (id, status, _) => {
			if (id == sleeping && status != WorkflowStatus.Active)
				after.Add(status.ToString());
		};
		await using (var run = new OrchestratorRun(target)) {
			broken = false;
			await target.ResumeWorkflowAsync(suspended);
			Assert.That(target.StartupReport.ActiveInstances, Is.EqualTo(2));
			Assert.That(target.StartupReport.SuspendedInstances, Is.EqualTo(1));
			Assert.That((await target.GetWorkflowInfoAsync(resting)).Step, Is.EqualTo(2));

			// The suspended one can be resumed and ends. The sleeping one wakes when it is due, unless its workflow's steps changed with
			// its state class, in which case it is suspended when it falls due.
			await run.WhenAsync((id, status, _) => id == suspended && status != WorkflowStatus.Active);
			await run.WhenAsync((id, status, _) => id == sleeping && status != WorkflowStatus.Active);
			Assert.That(await target.GetWorkflowInfoAsync(suspended), Is.Null);
			if (convertState)
				Assert.That(await target.ReadStateAsync<OtherState, string>(sleeping, state => $"{state.Text} {state.Number}"), Is.EqualTo("converted 3"));
		}
		Assert.That(after, Is.EqualTo(new[] { convertState ? "Suspended" : "Completed" }));

		// Neither orchestrator may have run
		Assert.That(() => target.ImportFrom(source), Throws.InvalidOperationException);
		Assert.That(() => OrchestratorRun.Create(folder, SampleWorkflows.Sleeper()).ImportFrom(target), Throws.InvalidOperationException);
	}

	/// <summary>An instance that no workflow of the new orchestrator takes ends the copy with an error that names it.</summary>
	[Test]
	public void ImportFrom_WithoutAWorkflowForAnInstance_Throws([Values("no such workflow", "another state class", "another former layout")] string reason) {
		// An instance of Sleeper, and a new orchestrator that has no Sleeper or one over another state class
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		OrchestratorRun.Create(folder, SampleWorkflows.Sleeper()).StartWorkflow("Sleeper", new TestState(), out var id);
		var other = WorkflowBuilder
			.CreateBuilder<OtherState>()
			.WithName("Sleeper")
			.Main(main => main
				.Execute(state => {
					state.Number++;
				})
			)
			.Build();
		var source = OrchestratorRun.Create(folder, reason == "another former layout" ? other : SampleWorkflows.Sleeper());
		var target = OrchestratorRun.Create(Path.Combine(Path.GetDirectoryName(folder), "next"), reason == "another state class" ? other : SampleWorkflows.Other());
		Assert.That(() => target.ImportFrom(source), Throws.InvalidOperationException.With.Message.Contains(id.ToString()));
	}

	/// <summary>After the shutdown the task of RunAsync has completed and calls that need a running orchestrator are refused.</summary>
	[Test]
	public async Task Shutdown_CompletesTheRun_AndRefusesLaterCalls() {
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var run = new OrchestratorRun(folder, SampleWorkflows.Looping());
		run.Orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out var id);
		await run.DisposeAsync();
		Assert.That(run.Running.IsCompletedSuccessfully, Is.True);
		Assert.That(() => run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Throws.InvalidOperationException);
		Assert.That(() => run.Orchestrator.GetWorkflowInfoAsync(id), Throws.InvalidOperationException);
		Assert.That(() => run.Orchestrator.RunAsync(), Throws.InvalidOperationException);
	}

	/// <summary>
	/// Many instances that start, sleep, take a trigger and end leave no object reachable in memory and no file, and memory does not grow from
	/// one batch to the next. It runs alone, because the memory it measures is the whole process's.
	/// </summary>
	[Test]
	[NonParallelizable]
	public async Task ManyInstances_LeaveNoObjectsInMemoryAndNoFiles() {
		// Five batches of a hundred instances each
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var definition = SampleWorkflows.Looping();
		var states = new List<WeakReference>();
		var memory = new List<long>();
		await using (var run = new OrchestratorRun(folder, definition)) {
			for (var batch = 0; batch < 5; batch++) {
				// Each instance sleeps in its loop, counts a trigger and is ended by another
				var ids = StartBatch(run.Orchestrator, states, 100);
				foreach (var id in ids)
					await run.WhenAtStepAsync(id, 2);
				foreach (var id in ids) {
					Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Is.True);
					Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Stop), Is.True);
				}
				foreach (var id in ids)
					await run.WhenAsync(id, WorkflowStatus.Completed);

				// Nothing is listed, and after a collection no state object of any batch is alive
				Assert.That(await run.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Active), Is.Empty);
				GC.Collect();
				GC.WaitForPendingFinalizers();
				memory.Add(GC.GetTotalMemory(true));
				Assert.That(states.Count(state => state.IsAlive), Is.EqualTo(0));
			}
		}

		// The later batches cost no memory beyond the second, and the folder holds nothing but the schedule
		TestContext.Out.WriteLine($"Memory after each batch: {string.Join(", ", memory.Select(bytes => $"{bytes / 1024} KB"))}");
		Assert.That(memory.Last() - memory[1], Is.LessThan(4 * 1024 * 1024));
		Assert.That(Directory.GetFileSystemEntries(folder).Select(Path.GetFileName), Is.EqualTo(new[] { "scheduler.db" }));
	}

	/// <summary>
	/// A start over a folder with a thousand sleeping instances puts them all on the schedule, from the stored schedule or, when that is lost,
	/// from their files. The test prints how long the start took.
	/// </summary>
	[Test]
	public async Task Start_OverManySleepingInstances_SchedulesThemAll([Values] bool hasSchedule) {
		// A thousand instances, stored and asleep
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		Guid[] sleeping;
		await using (var first = new OrchestratorRun(folder, SampleWorkflows.Looping())) {
			sleeping = StartBatch(first.Orchestrator, new List<WeakReference>(), 1000);
			foreach (var id in sleeping)
				await first.WhenAtStepAsync(id, 2);
		}

		// The next start reads the schedule or each of them
		if (!hasSchedule)
			File.Delete(Path.Combine(folder, "scheduler.db"));
		var started = DateTime.UtcNow;
		await using var second = new OrchestratorRun(folder, SampleWorkflows.Looping());
		var report = await second.Orchestrator.Started.WaitAsync(TimeSpan.FromSeconds(30));
		TestContext.Out.WriteLine($"Start over 1000 sleeping instances {(hasSchedule ? "with" : "without")} their schedule: {(DateTime.UtcNow - started).TotalMilliseconds:0} ms");
		Assert.That(report.ActiveInstances, Is.EqualTo(1000));

		// They are listed in the order they were started, and each still takes its trigger
		Assert.That((await second.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Active)).Select(info => info.ID), Is.EqualTo(sleeping));
		Assert.That(await second.Orchestrator.FireTriggerAsync(sleeping[500], TestTrigger.Stop), Is.True);
		await second.WhenAsync(sleeping[500], WorkflowStatus.Completed);
	}

	// Starts a batch of sleeping instances and keeps only weak references to their states, in a frame of its own so that no local of the
	// caller keeps a state alive.
	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
	private static Guid[] StartBatch(WorkflowOrchestrator orchestrator, List<WeakReference> states, int count) {
		var ids = new Guid[count];
		for (var index = 0; index < count; index++) {
			var state = new TestState { Active = true, Wait = TimeSpan.FromHours(1) };
			states.Add(new WeakReference(state));
			orchestrator.StartWorkflow("Looping", state, out ids[index]);
		}
		return ids;
	}
}
