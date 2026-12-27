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
using Sphere10.Framework.Data.Workflow;
using Sphere10.Framework.Workflow.Tests;

namespace Sphere10.Framework.Data.Tests.Workflow;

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

	/// <summary>
	/// The files name the library's classes in the namespace they had before the library moved into Sphere10.Framework.Data, and they match
	/// their workflow only because those names are read as the current ones. The name of the state class, which is the test's own, stays.
	/// </summary>
	[Test]
	public void StoreOfTheFirstBuild_NamesTheLibraryClassesInTheirFormerNamespace() {
		// Every instance file holds a layout in the former names
		var folder = CopyFixture(out var cleanup);
		using var scope = cleanup;
		var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Where(path => Path.GetFileName(path) != "scheduler.db").ToArray();
		Assert.That(files, Has.Length.EqualTo(2));
		var definition = Sleeper();
		foreach (var path in files) {
			string stored;
			using (var space = WorkflowInstanceFile.Open<UnreadState>(path, null))
				stored = space.GetAll<WorkflowInstance<UnreadState>>().Single().Layout;
			Assert.That(stored, Does.StartWith("Sphere10.Framework.Workflow.WorkflowInstance`1[Sphere10.Framework.Workflow.Tests.FixtureState]: "));
			Assert.That(stored, Does.Contain(" Sphere10.Framework.Workflow.WorkflowHistoryRecord[]"));

			// The layout differs from this build's as it is stored, and equals it as it is read
			Assert.That(stored, Is.Not.EqualTo(definition.Layout));
			Assert.That(WorkflowLayout.Read(stored), Is.EqualTo(definition.Layout));
			Assert.That(definition.Layout, Does.Contain("Sphere10.Framework.Data.Workflow.WorkflowInstance`1[Sphere10.Framework.Workflow.Tests.FixtureState]: "));
		}
	}

	/// <summary>Only the classes the library had in its former namespace are renamed. A product's classes and a longer namespace are not.</summary>
	[Test]
	public void LayoutOfTheFirstBuild_RenamesOnlyTheLibraryClasses() {
		Assert.That(
			WorkflowLayout.Read("Sphere10.Framework.Workflow.WorkflowInstance`1[Product.State]: Status Sphere10.Framework.Workflow.WorkflowStatus, History Sphere10.Framework.Workflow.WorkflowHistoryRecord[]\n"),
			Is.EqualTo("Sphere10.Framework.Data.Workflow.WorkflowInstance`1[Product.State]: Status Sphere10.Framework.Data.Workflow.WorkflowStatus, History Sphere10.Framework.Data.Workflow.WorkflowHistoryRecord[]\n")
		);
		var product = "Sphere10.Framework.Workflow.Tests.FixtureState: Text System.String, Kind Sphere10.Framework.Workflow.Unknown, Other My.Sphere10.Framework.Workflow.WorkflowStatus\n";
		Assert.That(WorkflowLayout.Read(product), Is.EqualTo(product));
		Assert.That(WorkflowLayout.Read(Sleeper().Layout), Is.EqualTo(Sleeper().Layout));
		Assert.That(WorkflowLayout.Read(null), Is.Null);
	}

	// Copies the fixture into a new folder, because a test never writes to the stored files, and gives the scope that deletes the folder.
	private static string CopyFixture(out IDisposable cleanup) {
		var folder = OrchestratorRun.NewFolder(out cleanup);
		Tools.FileSystem.CopyDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, "Workflow", "Fixtures", "workflows-build1"), folder, true);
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
