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
/// Tests the files the orchestrator keeps its instances in: their names, what a start makes of files that an interrupted process, another
/// build or damage left, and what decides whether a unit of work and the instances it started have happened.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class WorkflowStoreTests {

	/// <summary>How long a test waits for something that has to happen before it fails.</summary>
	private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

	/// <summary>Every instance has one file, named by its ID as the file store names it, which goes when the instance goes.</summary>
	[Test]
	public async Task Instance_IsAFileNamedByItsID() {
		// Two sleeping instances are two files. Beside them are the schedule and the orchestrator's claim on the folder.
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		await using (var run = new OrchestratorRun(folder, SampleWorkflows.Sleeper())) {
			run.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromHours(1) }, out var first);
			run.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromHours(1) }, out var second);
			await run.WhenAtStepAsync(first, 2);
			await run.WhenAtStepAsync(second, 2);
			Assert.That(StoredInstances(folder), Is.EquivalentTo(new[] { first, second }));
			Assert.That(File.Exists(Path.Combine(folder, first.ToString("N").Substring(0, 2), first.ToString("N").Substring(2))), Is.True);
			Assert.That(Directory.GetFiles(folder).Select(Path.GetFileName), Is.EquivalentTo(new[] { "orchestrator.lock", "scheduler.db" }));

			// An instance that goes takes its file along, and the other one stays
			Assert.That(await run.Orchestrator.TerminateWorkflowAsync(first), Is.True);
			Assert.That(StoredInstances(folder), Is.EqualTo(new[] { second }));
		}

		// The claim goes with the orchestrator
		Assert.That(Directory.GetFiles(folder).Select(Path.GetFileName), Is.EqualTo(new[] { "scheduler.db" }));
	}

	/// <summary>A start needs no running orchestrator. The instance is stored, and the next orchestrator that runs over the folder runs it.</summary>
	[Test]
	public async Task Start_WithoutARunningOrchestrator_IsRunByTheNextRun([Values("before the run", "for another orchestrator", "after the shutdown")] string when) {
		// Start an instance on an orchestrator that has not run yet or has stopped
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var orchestrator = OrchestratorRun.Create(folder, SampleWorkflows.Other());
		if (when == "after the shutdown")
			await using (new OrchestratorRun(orchestrator)) {
			}
		orchestrator.StartWorkflow("Other", new OtherState(), out var id);
		Assert.That(StoredInstances(folder), Is.EqualTo(new[] { id }));

		// The next run completes it
		await using var run = when == "before the run" ? new OrchestratorRun(orchestrator) : new OrchestratorRun(folder, SampleWorkflows.Other());
		await run.WhenAsync(id, WorkflowStatus.Completed);
		Assert.That(StoredInstances(folder), Is.Empty);
	}

	/// <summary>One orchestrator at a time runs over a folder. Another one is refused until the first has stopped.</summary>
	[Test]
	public async Task SecondOrchestratorOverTheFolder_IsRefused() {
		// The second run fails, and so does whoever waits for its start
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		Guid id;
		await using (var first = new OrchestratorRun(folder, SampleWorkflows.Looping())) {
			await first.Orchestrator.Started.WaitAsync(Limit);
			var second = OrchestratorRun.Create(folder, SampleWorkflows.Looping());
			Assert.That(second.Started.IsCompleted, Is.False, "An orchestrator has not started before it runs");
			Assert.That(async () => await second.RunAsync().WaitAsync(Limit), Throws.InvalidOperationException.With.Message.Contains("already runs"));
			Assert.That(async () => await second.Started, Throws.InvalidOperationException.With.Message.Contains("already runs"));
			Assert.That(() => second.GetWorkflowsAsync(WorkflowStatus.Active), Throws.InvalidOperationException);

			// The first is not disturbed
			first.Orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out id);
			await first.WhenAtStepAsync(id, 2);
		}

		// After it has stopped the folder is free
		await using var third = new OrchestratorRun(folder, SampleWorkflows.Looping());
		Assert.That((await third.Orchestrator.GetWorkflowInfoAsync(id)).Step, Is.EqualTo(2));
	}

	/// <summary>Cancelling the token of RunAsync stops the orchestrator, and a stop that was asked for before the run ends it at once.</summary>
	[Test]
	public async Task Run_EndsWhenItsTokenIsCancelledOrTheStopCameFirst([Values] bool stopFirst) {
		// An instance that is due, so a run that did not end would complete it
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var orchestrator = OrchestratorRun.Create(folder, SampleWorkflows.Other());
		using var source = new CancellationTokenSource();
		if (stopFirst)
			orchestrator.StartWorkflow("Other", new OtherState(), out _);

		// The run ends without an error
		if (stopFirst)
			orchestrator.NotifyShutdown();
		var running = orchestrator.RunAsync(source.Token);
		await orchestrator.Started.WaitAsync(Limit);
		if (!stopFirst) {
			Assert.That(running.IsCompleted, Is.False);
			source.Cancel();
		}
		await running.WaitAsync(Limit);
		Assert.That(StoredInstances(folder), Has.Length.EqualTo(stopFirst ? 1 : 0));
	}

	/// <summary>A start deletes the file of a start that never committed, and that of an instance which had ended.</summary>
	[Test]
	public async Task LeftoverFiles_AreDeletedAtTheStart([Values("without a record", "completed", "terminated")] string leftover) {
		// A file as an interrupted process leaves it
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		if (leftover == "without a record")
			using (var files = new GuidFileStore(folder))
				files.NewFile();
		else
			Store(folder, record => record.Status = leftover == "completed" ? WorkflowStatus.Completed : WorkflowStatus.Terminated);

		// The start removes it and reports nothing
		await using var run = new OrchestratorRun(folder, SampleWorkflows.Sleeper());
		var report = await run.Orchestrator.Started.WaitAsync(Limit);
		Assert.That(StoredInstances(folder), Is.Empty);
		Assert.That(report.ActiveInstances + report.SuspendedInstances + report.UnreadableInstances.Length, Is.EqualTo(0));
	}

	/// <summary>
	/// An instance whose file was written by a step exists when the step's own instance has counted that unit of work. Otherwise the process
	/// ended before the step committed, and the start deletes the file.
	/// </summary>
	[TestCase("has counted the unit", true)]
	[TestCase("has counted more units", true)]
	[TestCase("has not counted the unit", false)]
	[TestCase("has ended and its file is still there", true)]
	[TestCase("has ended and is gone", true)]
	public async Task InstanceStartedByAStep_ExistsWhenItsStarterCommitted(string starter, bool exists) {
		// A sleeping instance, and one that its third unit of work started
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var starterID = Guid.NewGuid();
		if (starter != "has ended and is gone")
			starterID = Store(folder, record => {
				record.UnitsOfWork = starter == "has not counted the unit" ? 2 : starter == "has counted more units" ? 4 : 3;
				record.DueTime = DateTime.UtcNow.AddHours(1);
				if (starter == "has ended and its file is still there")
					record.Status = WorkflowStatus.Completed;
			});
		var id = Store(folder, record => {
			record.StartedBy = starterID;
			record.StartedInUnit = 3;
		});

		// The started instance runs, or is gone before anything runs
		await using var run = new OrchestratorRun(folder, SampleWorkflows.Sleeper());
		await run.Orchestrator.Started.WaitAsync(Limit);
		if (exists)
			await run.WhenAsync(id, WorkflowStatus.Completed);
		else {
			Assert.That(StoredInstances(folder), Is.EqualTo(new[] { starterID }));
			Assert.That(await run.Orchestrator.GetWorkflowInfoAsync(id), Is.Null);
		}
	}

	/// <summary>
	/// While the file of its starter cannot be read, nobody can tell whether an instance exists. It waits with its starter, unless it has run.
	/// </summary>
	[Test]
	public async Task InstanceStartedByAnUnreadableOne_WaitsForItsStarter() {
		// A damaged file, an instance it started that has not run and one that has
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		using var files = new GuidFileStore(folder);
		var starter = Store(folder, record => {
			record.UnitsOfWork = 3;
			record.DueTime = DateTime.UtcNow.AddHours(1);
		});
		var waiting = Store(folder, record => {
			record.StartedBy = starter;
			record.StartedInUnit = 3;
		});
		var known = Store(folder, record => {
			record.StartedBy = starter;
			record.StartedInUnit = 2;
			record.UnitsOfWork = 1;
		});
		var intact = File.ReadAllBytes(files.GetFilePath(starter));
		File.WriteAllBytes(files.GetFilePath(starter), Garbage(intact.Length));

		// The start reports the two, and the third runs
		await using (var run = new OrchestratorRun(folder, SampleWorkflows.Sleeper())) {
			var report = await run.Orchestrator.Started.WaitAsync(Limit);
			await run.WhenAsync(known, WorkflowStatus.Completed);
			Assert.That(report.UnreadableInstances, Is.EquivalentTo(new[] { starter, waiting }));
			Assert.That(await run.Orchestrator.GetWorkflowInfoAsync(waiting), Is.Null);
		}

		// A start that can read the file again runs the waiting instance as well
		File.WriteAllBytes(files.GetFilePath(starter), intact);
		await using var later = new OrchestratorRun(folder, SampleWorkflows.Sleeper());
		await later.WhenAsync(waiting, WorkflowStatus.Completed);
		Assert.That(later.Orchestrator.StartupReport.UnreadableInstances, Is.Empty);
	}

	/// <summary>A file that cannot be read is reported and left as it is. It keeps neither the orchestrator nor another instance from running.</summary>
	[Test]
	public async Task UnreadableFile_IsReportedAndLeft([Values("damaged", "cut off", "open elsewhere")] string problem) {
		// One healthy instance and one whose file is damaged or open elsewhere
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		using var files = new GuidFileStore(folder);
		var healthy = Store(folder, _ => { });
		var problematic = Store(folder, _ => { });
		var path = files.GetFilePath(problematic);
		var intact = File.ReadAllBytes(path);
		if (problem != "open elsewhere")
			File.WriteAllBytes(path, problem == "damaged" ? Garbage(intact.Length) : intact.Take(intact.Length / 2).ToArray());
		var left = File.ReadAllBytes(path);
		var errors = new List<string>();

		// The orchestrator runs the healthy one and knows nothing of the other but its ID
		using (problem == "open elsewhere" ? File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None) : null) {
			var orchestrator = OrchestratorRun.Create(folder, SampleWorkflows.Sleeper());
			orchestrator.Logger = ErrorsTo(errors);
			await using var run = new OrchestratorRun(orchestrator);
			var report = await orchestrator.Started.WaitAsync(Limit);
			await run.WhenAsync(healthy, WorkflowStatus.Completed);
			Assert.That(report.ActiveInstances, Is.EqualTo(1));
			Assert.That(report.UnreadableInstances, Is.EqualTo(new[] { problematic }));
			Assert.That(await orchestrator.GetWorkflowInfoAsync(problematic), Is.Null);
			Assert.That(await orchestrator.FireTriggerAsync(problematic, TestTrigger.Poke), Is.False);
		}
		Assert.That(errors, Has.Some.Contains(problematic.ToString()));
		Assert.That(File.ReadAllBytes(path), Is.EqualTo(left));

		// Once the file is in order the next start runs the instance
		File.WriteAllBytes(path, intact);
		await using var later = new OrchestratorRun(folder, SampleWorkflows.Sleeper());
		await later.WhenAsync(problematic, WorkflowStatus.Completed);
	}

	/// <summary>
	/// Pages that a process had written before its commit are dropped with the unit of work they belong to, whether complete or not. A commit
	/// that was already decided is completed.
	/// </summary>
	[TestCase("pages without a commit", 0)]
	[TestCase("an empty page without a commit", 0)]
	[TestCase("pages of a decided commit", 1)]
	public async Task InterruptedUnitOfWork_CountsWhenItsCommitWasDecided(string leftover, int expected) {
		// What the file of a sleeping instance says before and after a trigger
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		using var files = new GuidFileStore(folder);
		Guid id;
		byte[] before;
		await using (var run = new OrchestratorRun(folder, SampleWorkflows.Looping())) {
			run.Orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out id);
			await run.WhenAtStepAsync(id, 2);
			before = File.ReadAllBytes(files.GetFilePath(id));
			Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Is.True);
		}

		// Put the folder into the state of a process that ended while it stored the trigger
		var path = files.GetFilePath(id);
		var after = File.ReadAllBytes(path);
		File.WriteAllBytes(path, before);
		Directory.CreateDirectory(PagesOf(path));
		File.WriteAllBytes(
			TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(
				PagesOf(path), FileIDOf(path), TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, 0
			),
			leftover == "an empty page without a commit" ? Array.Empty<byte>() : after
		);
		if (leftover == "pages of a decided commit")
			File.WriteAllBytes(CommitMarkerOf(path), Array.Empty<byte>());

		// The instance is there in any case, and the trigger counts when its commit was decided
		await using var later = new OrchestratorRun(folder, SampleWorkflows.Looping());
		Assert.That((await later.Orchestrator.GetWorkflowInfoAsync(id))?.Step, Is.EqualTo(2));
		Assert.That(await later.Orchestrator.ReadStateAsync<TestState, int>(id, state => state.Count), Is.EqualTo(expected));
		Assert.That(Directory.Exists(PagesOf(path)), Is.False);
	}

	/// <summary>
	/// An instance that fits none of the workflows is suspended when it is next touched, with its state untouched, and nothing else is
	/// affected. An orchestrator with its own workflow runs it on.
	/// </summary>
	[TestCase("other steps", "with other steps")]
	[TestCase("another name", "was not added")]
	[TestCase("another version", "was not added")]
	[TestCase("another state class", "with other stored members")]
	public async Task InstanceThatFitsNoWorkflow_IsSuspendedWhenTouched(string difference, string reason) {
		// An instance asleep on the first build of a workflow, and one of a workflow that stays as it is
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		Guid id, unaffected;
		await using (var first = new OrchestratorRun(folder, SampleWorkflows.Sleeper(), SampleWorkflows.Looping())) {
			first.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromHours(1) }, out id);
			first.Orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out unaffected);
			await first.WhenAtStepAsync(id, 2);
			await first.WhenAtStepAsync(unaffected, 2);
		}

		// The next build has the workflow changed
		WorkflowDefinitionBase changed = difference == "another state class"
			? WorkflowBuilder
				.CreateBuilder<OtherState>()
				.WithName("Sleeper")
				.Main(main => main
					.Execute(state => {
						state.Number++;
					})
				)
				.OnTrigger(TestTrigger.Poke, trigger => trigger
					.Execute(state => {
						state.Number++;
					})
				)
				.Build()
			: WorkflowBuilder
				.CreateBuilder<TestState>()
				.WithName(difference == "another name" ? "Renamed" : "Sleeper")
				.WithVersion(difference == "another version" ? 2 : 1)
				.Main(main => main
					.Execute(state => state.Log.Add("new"))
					.Delay(state => state.Wait)
				)
				.OnTrigger(TestTrigger.Poke, trigger => trigger
					.Execute(state => state.Log.Add("poke"))
				)
				.Build();
		var errors = new List<string>();
		var orchestrator = OrchestratorRun.Create(folder, changed, SampleWorkflows.Looping());
		orchestrator.Logger = ErrorsTo(errors);
		await using (var second = new OrchestratorRun(orchestrator)) {
			// The start leaves the instance alone. A trigger finds that it does not fit, and it stays suspended until its own workflow is back.
			Assert.That((await orchestrator.Started.WaitAsync(Limit)).ActiveInstances, Is.EqualTo(2));
			Assert.That(await orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Is.False);
			Assert.That(second.Count(id, WorkflowStatus.Suspended), Is.EqualTo(1));
			Assert.That((await orchestrator.GetWorkflowInfoAsync(id)).Status, Is.EqualTo(WorkflowStatus.Suspended));
			Assert.That((await orchestrator.GetWorkflowInfoAsync(id)).DueTime, Is.Null);
			Assert.That(errors, Has.One.Contains(id.ToString()).And.One.Contains(reason));
			Assert.That(() => orchestrator.ResumeWorkflowAsync(id), Throws.InvalidOperationException.With.Message.Contains(reason));
			Assert.That((await orchestrator.GetWorkflowInfoAsync(id)).Status, Is.EqualTo(WorkflowStatus.Suspended));
			if (difference == "other steps")
				Assert.That(await orchestrator.ReadStateAsync<TestState, int>(id, state => state.Log.Count), Is.EqualTo(1));
			else
				Assert.That(() => orchestrator.ReadStateAsync<TestState, int>(id, state => state.Log.Count), Throws.InvalidOperationException.With.Message.Contains(reason));

			// The other instance runs as ever
			Assert.That(await orchestrator.FireTriggerAsync(unaffected, TestTrigger.Stop), Is.True);
			await second.WhenAsync(unaffected, WorkflowStatus.Completed);
		}

		// The build it was started on resumes it with the state it had
		await using var third = new OrchestratorRun(folder, SampleWorkflows.Sleeper());
		Assert.That(await third.Orchestrator.ReadStateAsync<TestState, string>(id, state => string.Join(",", state.Log)), Is.EqualTo("before"));
		Assert.That(third.Orchestrator.StartupReport.SuspendedInstances, Is.EqualTo(1));
		await third.Orchestrator.ResumeWorkflowAsync(id);
		await third.WhenAsync(id, WorkflowStatus.Completed);
	}

	/// <summary>A changed state class is described in the reason, so that a reader of the log knows what to do.</summary>
	[Test]
	public async Task InstanceWithAnotherLayout_IsDescribedWithTheMembersThatDiffer() {
		// An instance whose layout names a member the state class no longer has
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var id = Store(folder, record => record.Layout = record.Layout.Replace("Count System.Int32", "Number System.Int32"));
		var errors = new List<string>();
		var orchestrator = OrchestratorRun.Create(folder, SampleWorkflows.Sleeper());
		orchestrator.Logger = ErrorsTo(errors);

		// It is suspended when it falls due, which is at once
		await using var run = new OrchestratorRun(orchestrator);
		await run.WhenAsync(id, WorkflowStatus.Suspended);
		Assert.That(errors, Has.One.Contains("ImportFrom").And.One.Match("Only in the file: .*Number System.Int32.*Only in the orchestrator: .*Count System.Int32"));
	}

	/// <summary>An instance can be terminated whether or not its workflow was added.</summary>
	[Test]
	public async Task TerminateWorkflow_DeletesAnInstanceOfAMissingWorkflow() {
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var id = Store(folder, record => record.DueTime = DateTime.UtcNow.AddHours(1));
		await using var run = new OrchestratorRun(folder, SampleWorkflows.Other());
		Assert.That(await run.Orchestrator.TerminateWorkflowAsync(id), Is.True);
		Assert.That(run.Count(id, WorkflowStatus.Terminated), Is.EqualTo(1));
		Assert.That(StoredInstances(folder), Is.Empty);
	}

	/// <summary>A step whose state cannot be stored has not happened. The instances it started are gone, and the error is recorded on its own.</summary>
	[Test]
	public async Task CommitThatFails_TakesTheStartedInstancesWithIt() {
		// A step that starts an instance and then leaves a state that throws while it is written
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		WorkflowOrchestrator orchestrator = null;
		var childID = Guid.Empty;
		var definition = WorkflowBuilder
			.CreateBuilder<FragileState>()
			.WithName("Fragile")
			.Main(main => main
				.Execute(state => {
					state.Number = 7;
					orchestrator.StartWorkflow("Other", new OtherState(), out childID);
					state.IsBroken = true;
				})
			)
			.Build();
		orchestrator = OrchestratorRun.Create(folder, definition, SampleWorkflows.Other());
		await using var run = new OrchestratorRun(orchestrator);

		// The instance is suspended with the state it had before the step, and it is the only one
		orchestrator.StartWorkflow("Fragile", new FragileState(), out var id);
		await run.WhenAsync(id, WorkflowStatus.Suspended);
		Assert.That((await orchestrator.GetWorkflowInfoAsync(id)).History.Last().Detail, Does.Contain("cannot be written"));
		Assert.That(await orchestrator.ReadStateAsync<FragileState, int>(id, state => state.Number), Is.EqualTo(0));
		Assert.That(childID, Is.Not.EqualTo(Guid.Empty));
		Assert.That(StoredInstances(folder), Is.EqualTo(new[] { id }));
		Assert.That(run.Count(childID, WorkflowStatus.Active), Is.EqualTo(0));
	}

	/// <summary>
	/// A commit that reports an error after it has happened counts with the instances its unit started, at once when the file can be read and
	/// otherwise from the next start. Its step is not run again.
	/// </summary>
	[Test]
	[Platform("Win", Reason = "The test keeps a file from being deleted by holding it open, which only Windows enforces")]
	public async Task CommitThatReportsAnErrorAfterItHappened_Counts([Values] bool canBeReadAgain) {
		// A step that starts an instance and then holds on to the file that marks its own commit, so the commit cannot delete it
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		using var files = new GuidFileStore(folder);
		using var isIDKnown = new ManualResetEventSlim();
		WorkflowOrchestrator orchestrator = null;
		FileStream held = null;
		Guid id = Guid.Empty, childID = Guid.Empty;
		var runs = 0;
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Holding")
			.Main(main => main
				.Execute(_ => {
					runs++;
					isIDKnown.Wait(Limit);
					orchestrator.StartWorkflow("Other", new OtherState(), out childID);
					held = HoldCommitMarker(files.GetFilePath(id));
				})
				.Execute(state => state.Log.Add("second step"))
			)
			.Build();

		// The marker is let go when the commit has reported its error, or only after the orchestrator has given up on the instance
		orchestrator = OrchestratorRun.Create(folder, definition, SampleWorkflows.Other());
		var isGivenUp = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		orchestrator.Logger = new ActionLogger(message => {
			if (canBeReadAgain && message.Contains("reported an error"))
				held.Dispose();
			if (message.Contains("could not be read after that"))
				isGivenUp.SetResult(true);
		});
		await using (var run = new OrchestratorRun(orchestrator)) {
			orchestrator.StartWorkflow("Holding", new TestState(), out id);
			isIDKnown.Set();
			if (canBeReadAgain) {
				await run.WhenAsync(id, WorkflowStatus.Completed);
				await run.WhenAsync(childID, WorkflowStatus.Completed);
			} else {
				await isGivenUp.Task.WaitAsync(Limit);
				Assert.That(await orchestrator.GetWorkflowInfoAsync(id), Is.Null);
				Assert.That(StoredInstances(folder), Is.EquivalentTo(new[] { id, childID }));
				Assert.That(run.Count(childID, WorkflowStatus.Active), Is.EqualTo(0));
			}
		}

		// The next start finds both, and the step does not run a second time
		held.Dispose();
		if (!canBeReadAgain) {
			await using var later = new OrchestratorRun(folder, definition, SampleWorkflows.Other());
			await later.WhenAsync(id, WorkflowStatus.Completed);
			await later.WhenAsync(childID, WorkflowStatus.Completed);
		}
		Assert.That(runs, Is.EqualTo(1));
		Assert.That(StoredInstances(folder), Is.Empty);
	}

	/// <summary>An instance whose file cannot be opened when it is due has run nothing, and is tried again.</summary>
	[Test]
	public async Task DueInstanceWhoseFileIsOpenElsewhere_IsTriedAgain() {
		// Hold the file of a sleeping instance until the orchestrator has failed to open it
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		using var files = new GuidFileStore(folder);
		using var hasFailed = new ManualResetEventSlim();
		var orchestrator = OrchestratorRun.Create(folder, SampleWorkflows.Sleeper());
		orchestrator.Logger = new ActionLogger(message => {
			if (message.Contains("failed and was rolled back"))
				hasFailed.Set();
		});
		await using var run = new OrchestratorRun(orchestrator);

		// Its arrival at the Delay is held until the file is held, so a slow machine cannot let it wake first
		using var asleep = run.HoldWhen((_, status, step) => status == WorkflowStatus.Active && step == 2);
		orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromSeconds(1) }, out var id);
		await asleep.Reached;
		using (File.Open(files.GetFilePath(id), FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
			asleep.Dispose();
			Assert.That(hasFailed.Wait(Limit), Is.True);
		}

		// It completes without being suspended
		await run.WhenAsync(id, WorkflowStatus.Completed);
		Assert.That(run.Count(id, WorkflowStatus.Suspended), Is.EqualTo(0));
	}

	// Writes an instance of the Sleeper workflow the way the orchestrator does, after the test has changed its record. It is due and does not
	// sleep, unless the test says otherwise.
	private static Guid Store(string folder, Action<WorkflowInstance<TestState>> change) {
		using var files = new GuidFileStore(folder);
		var definition = SampleWorkflows.Sleeper();
		var record = definition.Start(new TestState(), null, Guid.NewGuid(), DateTime.UtcNow);
		change(record);
		using var space = definition.OpenFile(files.RegisterFile(record.ID), null);
		definition.Add(space, record);
		space.Commit();
		return record.ID;
	}

	// Gives the IDs the file store finds in the folder.
	private static Guid[] StoredInstances(string folder) {
		using var files = new GuidFileStore(folder);
		return files.FileKeys.ToArray();
	}

	// Gives bytes that are no Object Space.
	private static byte[] Garbage(int length)
		=> Enumerable.Repeat((byte)0xAB, length).ToArray();

	// Gives a logger that collects the errors it is given, from any thread.
	private static ILogger ErrorsTo(List<string> errors)
		=> new ActionLogger(_ => { }, _ => { }, _ => { }, message => {
			lock (errors)
				errors.Add(message);
		});

	// Gives the folder in which the file keeps the pages of an open transaction.
	private static string PagesOf(string path)
		=> path + Sphere10FrameworkDefaults.TransactionalPageFolder;

	// Gives the ID that the names of the file's pages and markers begin with.
	private static Guid FileIDOf(string path)
		=> TransactionalFileMappedBuffer.ComputeFileID(Tools.FileSystem.GetCaseCorrectFilePath(path));

	// Gives the file that says that the pages beside it are committed.
	private static string CommitMarkerOf(string path)
		=> TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(PagesOf(path), FileIDOf(path), TransactionalFileMappedBuffer.FileMarkerType.Committing);

	// Creates the file that marks a commit and holds it open, so that the next commit stores everything and then fails to delete it.
	internal static FileStream HoldCommitMarker(string path) {
		Directory.CreateDirectory(PagesOf(path));
		File.WriteAllBytes(CommitMarkerOf(path), Array.Empty<byte>());
		return File.Open(CommitMarkerOf(path), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
	}

	#region Inner Types

	/// <summary>A state that a step can make impossible to store.</summary>
	private class FragileState {

		/// <summary>Whether reading <see cref="Number"/> throws, which is what storing the state does.</summary>
		[Transient]
		public bool IsBroken { get; set; }

		/// <summary>A stored number.</summary>
		public int Number {
			get => IsBroken ? throw new FormatException("This state cannot be written") : field;
			set;
		}
	}

	#endregion
}
