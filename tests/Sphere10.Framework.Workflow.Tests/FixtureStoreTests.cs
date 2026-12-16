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
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Workflow.Tests;

/// <summary>
/// Opens a store that the first build of the library wrote, so a later build that can no longer read it fails here. The folder
/// <c>Fixtures/workflows-build1</c> was written on 15 December 2026 by an orchestrator over the two workflows below. It holds the file of
/// one instance asleep in the Delay of <c>FixtureSleeper</c> for a hundred years, that of one instance of <c>FixtureFailing</c> which was
/// suspended at its second step, and the schedule. The folder is never written again. A deliberate change of the stored format adds a new
/// one beside it.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FixtureStoreTests {

	/// <summary>The files open, and their two instances are where the first build left them, whether or not the schedule is there.</summary>
	[Test]
	public async Task StoreOfTheFirstBuild_OpensWithItsInstances([Values] bool hasSchedule) {
		// Nothing is logged as an error, which a schedule that cannot be read would be
		var folder = CopyFixture(out var cleanup);
		using var scope = cleanup;
		if (!hasSchedule)
			File.Delete(Path.Combine(folder, "scheduler.db"));
		var errors = new List<string>();
		var orchestrator = OrchestratorRun.Create(folder, Sleeper(), Failing());
		orchestrator.Logger = new ActionLogger(_ => { }, _ => { }, _ => { }, errors.Add);
		await using var run = new OrchestratorRun(orchestrator);
		Assert.That((await orchestrator.Started).ActiveInstances, Is.EqualTo(1));
		Assert.That(errors, Is.Empty);

		// Both instances say what the first build stored
		var sleeping = (await run.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Active)).Single();
		var suspended = (await run.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Suspended)).Single();
		Assert.That(run.Orchestrator.StartupReport.UnreadableInstances, Is.Empty);
		Assert.That(sleeping.WorkflowName, Is.EqualTo("FixtureSleeper"));
		Assert.That(sleeping.Step, Is.EqualTo(2));
		Assert.That(sleeping.StepName, Is.EqualTo("Delay"));
		Assert.That(sleeping.StartTrigger, Is.EqualTo("TestTrigger.Poke"));
		Assert.That(sleeping.DueTime, Is.GreaterThan(new DateTime(2100, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
		Assert.That(
			sleeping.History.Select(record => record.Kind),
			Is.EqualTo(new[] { WorkflowHistoryKind.Started, WorkflowHistoryKind.Step, WorkflowHistoryKind.Trigger })
		);
		Assert.That(await run.Orchestrator.ReadStateAsync<FixtureState, string>(sleeping.ID, state => $"{state.Text} {state.Number}"), Is.EqualTo("written by build 1 8"));
		Assert.That(suspended.WorkflowName, Is.EqualTo("FixtureFailing"));
		Assert.That(suspended.Step, Is.EqualTo(2));
		Assert.That(suspended.Attempt, Is.EqualTo(1));
		Assert.That(suspended.DueTime, Is.Null);
		Assert.That(suspended.History.Last().Kind, Is.EqualTo(WorkflowHistoryKind.Error));
	}

	/// <summary>The instances continue. The sleeping one takes a trigger, and the suspended one runs its step again when it is resumed.</summary>
	[Test]
	public async Task StoreOfTheFirstBuild_ContinuesItsInstances() {
		// The sleeping instance counts a trigger
		var folder = CopyFixture(out var cleanup);
		using var scope = cleanup;
		await using var run = new OrchestratorRun(folder, Sleeper(), Failing());
		var sleeping = (await run.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Active)).Single().ID;
		var suspended = (await run.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Suspended)).Single().ID;
		Assert.That(await run.Orchestrator.FireTriggerAsync(sleeping, TestTrigger.Poke), Is.True);
		Assert.That(await run.Orchestrator.ReadStateAsync<FixtureState, int>(sleeping, state => state.Number), Is.EqualTo(9));

		// The suspended instance still fails when it is resumed as it is, and is terminated
		await run.Orchestrator.ResumeWorkflowAsync(suspended);
		await run.WhenAsync((id, status, _) => id == suspended && status == WorkflowStatus.Suspended);
		Assert.That((await run.Orchestrator.GetWorkflowInfoAsync(suspended)).Attempt, Is.EqualTo(2));
		Assert.That(await run.Orchestrator.TerminateWorkflowAsync(suspended), Is.True);
		Assert.That(await run.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Suspended), Is.Empty);
	}

	// Copies the fixture into a new folder, because a test never writes to the stored files, and gives the scope that deletes the folder.
	private static string CopyFixture(out IDisposable cleanup) {
		var folder = OrchestratorRun.NewFolder(out cleanup);
		Tools.FileSystem.CopyDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", "workflows-build1"), folder, true);
		return folder;
	}

	// The fixture's sleeping workflow. Its steps are part of what the file stores, so they never change.
	private static WorkflowDefinition<FixtureState> Sleeper()
		=> WorkflowBuilder
			.CreateBuilder<FixtureState>()
			.WithName("FixtureSleeper")
			.Main(main => main
				.Execute(state => {
					state.Text = "written by build 1";
				})
				.Delay(state => state.Wait)
				.Execute(state => {
					state.Text = "woke";
				})
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => {
					state.Number++;
				})
			)
			.Build();

	// The fixture's failing workflow, whose second step throws for as long as its state says it is broken.
	private static WorkflowDefinition<FixtureState> Failing()
		=> WorkflowBuilder
			.CreateBuilder<FixtureState>()
			.WithName("FixtureFailing")
			.Main(main => main
				.Execute(state => {
					state.Number = 5;
				})
				.Execute(state => {
					if (state.Broken)
						throw new FormatException("broken in build 1");
				})
			)
			.Build();
}
