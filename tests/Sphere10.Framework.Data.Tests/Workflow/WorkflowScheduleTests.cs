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
/// Tests the scheduler's Object Space: that it holds a job for exactly the instances that sleep, that a start trusts it and reads only the
/// instances without a job, and that it is made again when it is lost, damaged or behind the instances.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class WorkflowScheduleTests {

	/// <summary>How long a test waits for something that has to happen before it fails.</summary>
	private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

	/// <summary>The schedule keeps what was committed and drops what was not.</summary>
	[Test]
	public void Schedule_KeepsWhatWasCommitted() {
		// Two jobs, of which one is changed and one removed
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		Directory.CreateDirectory(folder);
		var path = Path.Combine(folder, "scheduler.db");
		var kept = Guid.NewGuid();
		var removed = Guid.NewGuid();
		var dueTime = DateTime.UtcNow.AddHours(1);
		using (var schedule = new WorkflowSchedule(path)) {
			schedule.Open();
			schedule.Set(kept, 1, dueTime);
			schedule.Set(removed, 1, dueTime);
			schedule.Commit();
			schedule.Set(kept, 4, dueTime.AddHours(1));
			schedule.Set(removed, 0, null);

			// One that comes and goes between two commits and one that was never there change nothing
			var passing = Guid.NewGuid();
			schedule.Set(passing, 1, dueTime);
			schedule.Set(passing, 0, null);
			schedule.Set(Guid.NewGuid(), 0, null);
			schedule.Commit();

			// Opening it again while it is open changes nothing, and what follows is never committed
			schedule.Open();
			schedule.Set(Guid.NewGuid(), 1, dueTime);
			schedule.Set(kept, 5, dueTime);
		}

		// The same object can open the file again
		var later = new WorkflowSchedule(path);
		Assert.That(later.Jobs, Is.Empty);
		for (var round = 0; round < 2; round++) {
			later.Open();
			var job = later.Jobs.Single();
			Assert.That(job.InstanceID, Is.EqualTo(kept));
			Assert.That(job.Step, Is.EqualTo(4));
			Assert.That(job.DueTime, Is.EqualTo(dueTime.AddHours(1)));
			Assert.That(job.DueTime.Kind, Is.EqualTo(DateTimeKind.Utc));
			later.Dispose();
		}

		// Made again it is empty
		later.Open();
		later.Recreate();
		Assert.That(later.Jobs, Is.Empty);
		later.Dispose();
	}

	/// <summary>An instance has a job while it sleeps, with the step and the time its own file says, and none when it is due, suspended or gone.</summary>
	[Test]
	public async Task Instance_HasAJobWhileItSleeps() {
		// One that sleeps untouched, one that takes a trigger in its sleep, one that is suspended and one that has ended
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		WorkflowInstanceInfo untouched, poked;
		Guid ended;
		await using (var run = new OrchestratorRun(folder, SampleWorkflows.Looping(), SampleWorkflows.Failing(() => true, null))) {
			run.Orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out var first);
			run.Orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(2) }, out var second);
			run.Orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(3) }, out ended);
			run.Orchestrator.StartWorkflow("Failing", new TestState(), out var suspended);
			foreach (var id in new[] { first, second, ended })
				await run.WhenAtStepAsync(id, 2);
			await run.WhenAsync(suspended, WorkflowStatus.Suspended);
			Assert.That(await run.Orchestrator.FireTriggerAsync(second, TestTrigger.Poke), Is.True);
			Assert.That(await run.Orchestrator.FireTriggerAsync(second, TestTrigger.Unknown), Is.False);
			Assert.That(await run.Orchestrator.TerminateWorkflowAsync(ended), Is.True);
			untouched = await run.Orchestrator.GetWorkflowInfoAsync(first);
			poked = await run.Orchestrator.GetWorkflowInfoAsync(second);
		}

		// Only the two that sleep have a job
		Assert.That(
			ReadJobs(folder),
			Is.EquivalentTo(new[] { $"{untouched.ID} at 2 until {untouched.DueTime:O}", $"{poked.ID} at 2 until {poked.DueTime:O}" })
		);
	}

	/// <summary>A trigger that moves a sleeping instance on to another sleep moves its job to the new step and time.</summary>
	[Test]
	public async Task TriggerThatMovesAnInstance_MovesItsJob() {
		// The trigger ends the loop in which the instance sleeps for an hour, and it goes on to a sleep of five hours
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Moving")
			.Main(main => main
				.While(state => state.Active, loop => loop
					.Delay(_ => TimeSpan.FromHours(1))
				)
				.Delay(_ => TimeSpan.FromHours(5))
			)
			.OnTrigger(TestTrigger.Stop, trigger => trigger
				.Execute(state => {
					state.Active = false;
				})
			)
			.Build();
		WorkflowInstanceInfo info;
		await using (var run = new OrchestratorRun(folder, definition)) {
			run.Orchestrator.StartWorkflow("Moving", new TestState { Active = true }, out var id);
			await run.WhenAtStepAsync(id, 2);
			Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Stop), Is.True);
			info = await run.Orchestrator.GetWorkflowInfoAsync(id);
		}
		Assert.That(info.DueTime, Is.GreaterThan(DateTime.UtcNow.AddHours(4)));
		Assert.That(ReadJobs(folder), Is.EqualTo(new[] { $"{info.ID} at 3 until {info.DueTime:O}" }));
	}

	/// <summary>
	/// A start does not open the file of an instance that has a job. It runs the instance when the job says, also one whose time came while no
	/// orchestrator ran.
	/// </summary>
	[Test]
	public async Task Start_DoesNotOpenSleepingInstances() {
		// Two sleeping instances, one of them for a second only. The orchestrator stops as that one arrives at its Delay, so a slow machine
		// cannot let it wake before the restart.
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		using var files = new GuidFileStore(folder);
		Guid sleeping, overdue;
		await using (var first = new OrchestratorRun(folder, SampleWorkflows.Sleeper())) {
			first.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromHours(1) }, out sleeping);
			await first.WhenAtStepAsync(sleeping, 2);
			first.ShutDownWhen((id, status, step) => id != sleeping && status == WorkflowStatus.Active && step == 2);
			first.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromSeconds(1) }, out overdue);
			await first.WhenAtStepAsync(overdue, 2);
		}
		await Task.Delay(1100);

		// The next start succeeds while nobody can open the file of the one that still sleeps
		await using var second = new OrchestratorRun(folder, SampleWorkflows.Sleeper());
		using (File.Open(files.GetFilePath(sleeping), FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
			var report = await second.Orchestrator.Started.WaitAsync(Limit);
			Assert.That(report.ActiveInstances, Is.EqualTo(2));
			Assert.That(report.UnreadableInstances, Is.Empty);
			await second.WhenAsync(overdue, WorkflowStatus.Completed);

			// A list leaves out what it cannot read, and a question about the instance itself fails
			Assert.That(await second.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Active), Is.Empty);
			Assert.That(() => second.Orchestrator.GetWorkflowInfoAsync(sleeping), Throws.InstanceOf<IOException>());
		}

		// Once the file can be read the instance is matched with its workflow
		Assert.That((await second.Orchestrator.GetWorkflowInfoAsync(sleeping)).StepName, Is.EqualTo("Delay"));
		Assert.That((await second.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Active)).Single().ID, Is.EqualTo(sleeping));
	}

	/// <summary>A sleeping instance whose file is damaged can be terminated, although the file says nothing any more.</summary>
	[Test]
	public async Task DamagedSleepingInstance_CanBeTerminated() {
		// Damage the file of an instance that has a job
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		using var files = new GuidFileStore(folder);
		Guid id;
		await using (var first = new OrchestratorRun(folder, SampleWorkflows.Sleeper())) {
			first.Orchestrator.StartWorkflow("Sleeper", new TestState { Wait = TimeSpan.FromHours(1) }, out id);
			await first.WhenAtStepAsync(id, 2);
		}
		File.WriteAllBytes(files.GetFilePath(id), Enumerable.Repeat((byte)0xAB, 4000).ToArray());

		// A trigger fails on it, and the termination removes the file and the job
		await using (var second = new OrchestratorRun(folder, SampleWorkflows.Sleeper())) {
			Assert.That(() => second.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Throws.Exception);
			Assert.That(await second.Orchestrator.TerminateWorkflowAsync(id), Is.True);
			Assert.That(second.Steps(id), Is.EqualTo(new[] { 2 }));
		}
		Assert.That(files.FileKeys, Is.Empty);
		Assert.That(ReadJobs(folder), Is.Empty);
	}

	/// <summary>
	/// A schedule that is lost, damaged or behind the instances is brought in line with them at the start, and none of them is lost or moved.
	/// </summary>
	[TestCase("the file is gone")]
	[TestCase("the file is empty")]
	[TestCase("the file is damaged")]
	[TestCase("the file is cut off")]
	[TestCase("the file is another kind of Object Space")]
	[TestCase("a job is missing")]
	[TestCase("a job has no instance")]
	[TestCase("pages of an open commit are left")]
	public async Task Start_BringsTheScheduleInLine(string problem) {
		// Two sleeping instances and their schedule
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var ids = new Guid[2];
		await using (var first = new OrchestratorRun(folder, SampleWorkflows.Looping())) {
			for (var index = 0; index < ids.Length; index++) {
				first.Orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1 + index) }, out ids[index]);
				await first.WhenAtStepAsync(ids[index], 2);
			}
		}
		var jobs = ReadJobs(folder);
		Assert.That(jobs, Has.Length.EqualTo(2));

		// Spoil the schedule
		var path = Path.Combine(folder, "scheduler.db");
		var intact = File.ReadAllBytes(path);
		switch (problem) {
			case "the file is gone":
				File.Delete(path);
				break;
			case "the file is empty":
				File.WriteAllBytes(path, Array.Empty<byte>());
				break;
			case "the file is damaged":
				File.WriteAllBytes(path, Enumerable.Repeat((byte)0xAB, intact.Length).ToArray());
				break;
			case "the file is cut off":
				File.WriteAllBytes(path, intact.Take(intact.Length / 2).ToArray());
				break;
			case "the file is another kind of Object Space":
				using (var files = new GuidFileStore(folder))
					File.Copy(files.GetFilePath(ids[0]), path, true);
				break;
			case "a job is missing":
			case "a job has no instance":
				using (var schedule = new WorkflowSchedule(path)) {
					schedule.Open();
					schedule.Set(problem == "a job is missing" ? ids[0] : Guid.NewGuid(), 2, problem == "a job is missing" ? null : DateTime.UtcNow);
					schedule.Commit();
				}
				break;
			case "pages of an open commit are left":
				Directory.CreateDirectory(path + ".txn");
				File.WriteAllBytes(
					TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(
						path + ".txn",
						TransactionalFileMappedBuffer.ComputeFileID(Tools.FileSystem.GetCaseCorrectFilePath(path)),
						TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage,
						0
					),
					Array.Empty<byte>()
				);
				break;
		}

		// The next start has both instances, and they have not moved
		var errors = new List<string>();
		var orchestrator = OrchestratorRun.Create(folder, SampleWorkflows.Looping());
		orchestrator.Logger = new ActionLogger(_ => { }, _ => { }, _ => { }, message => {
			lock (errors)
				errors.Add(message);
		});
		await using (var second = new OrchestratorRun(orchestrator)) {
			var report = await orchestrator.Started.WaitAsync(Limit);
			Assert.That(report.ActiveInstances, Is.EqualTo(2));
			Assert.That((await orchestrator.GetWorkflowsAsync(WorkflowStatus.Active)).Select(info => $"{info.ID} at {info.Step} until {info.DueTime:O}"), Is.EquivalentTo(jobs));
		}
		Assert.That(ReadJobs(folder), Is.EquivalentTo(jobs));

		// Only a file that cannot be read is worth a message
		Assert.That(errors, problem is "the file is damaged" or "the file is cut off" or "the file is another kind of Object Space" ? Has.Count.EqualTo(1) : Is.Empty);
	}

	/// <summary>
	/// The job of a sleeping instance is taken out before anything happens to the instance. When that cannot be stored, a trigger fails before
	/// its block runs, and the orchestrator goes on once the schedule can be stored again.
	/// </summary>
	[Test]
	[Platform("Win", Reason = "The test keeps a file from being deleted by holding it open, which only Windows enforces")]
	public async Task ScheduleThatCannotBeStored_KeepsTheTriggerFromRunning() {
		// A sleeping instance
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		await using var run = new OrchestratorRun(folder, SampleWorkflows.Looping());
		run.Orchestrator.StartWorkflow("Looping", new TestState { Active = true, Wait = TimeSpan.FromHours(1) }, out var id);
		await run.WhenAtStepAsync(id, 2);
		Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Is.True);

		// The schedule's next commits report an error
		using (WorkflowStoreTests.HoldCommitMarker(Path.Combine(folder, "scheduler.db")))
			Assert.That(() => run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Throws.InvalidOperationException.With.Message.Contains("stored schedule"));
		Assert.That(await run.Orchestrator.ReadStateAsync<TestState, int>(id, state => state.Count), Is.EqualTo(1));

		// The trigger works again as soon as the schedule can be stored
		Assert.That(await run.Orchestrator.FireTriggerAsync(id, TestTrigger.Poke), Is.True);
		Assert.That(await run.Orchestrator.ReadStateAsync<TestState, int>(id, state => state.Count), Is.EqualTo(2));
		Assert.That(await run.Orchestrator.TerminateWorkflowAsync(id), Is.True);
	}

	/// <summary>Many instances that go to sleep and wake up at the same time each get their job and lose it again.</summary>
	[Test]
	public async Task ManyInstancesAtOnce_LeaveNoJobs() {
		// Each sleeps three times for a moment
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Napping")
			.Main(main => main
				.Delay(_ => TimeSpan.FromMilliseconds(200))
				.Delay(_ => TimeSpan.FromMilliseconds(200))
				.Delay(_ => TimeSpan.FromMilliseconds(200))
			)
			.Build();
		await using (var run = new OrchestratorRun(folder, definition)) {
			var ids = new Guid[100];
			Parallel.For(0, ids.Length, index => run.Orchestrator.StartWorkflow("Napping", new TestState(), out ids[index]));
			foreach (var id in ids)
				await run.WhenAsync(id, WorkflowStatus.Completed);
		}
		Assert.That(ReadJobs(folder), Is.Empty);
	}

	// Describes the jobs of the stored schedule, which no orchestrator may have open.
	private static string[] ReadJobs(string folder) {
		using var schedule = new WorkflowSchedule(Path.Combine(folder, "scheduler.db"));
		schedule.Open();
		return schedule.Jobs.Select(job => $"{job.InstanceID} at {job.Step} until {job.DueTime:O}").ToArray();
	}
}
