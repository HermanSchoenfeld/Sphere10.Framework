// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Utils.BlazorTester.Showcase.Wizards;
using Sphere10.Framework.Web.AspNetCore.Blazor.UI.Wizard;
using Sphere10.Framework.Web.AspNetCore.Blazor.Wizard;

namespace Sphere10.Framework.Web.AspNetCore.Blazor.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class GuidedWorkspaceWizardTests {
	private static readonly Type[] _settingsRoute = {
		typeof(WorkspaceStartingPresetStep), typeof(WorkspaceCapacityStep), typeof(WorkspaceAccessStep), typeof(WorkspaceDigestStep), typeof(WorkspaceReviewStep)
	};

	[TestCase("Solo", false)]
	[TestCase("Team", true)]
	public async Task ModeBuildsTheChosenRouteAndBackPreservesTheDraft(string mode, bool hasReviewers) {
		var draft = new WorkspaceSetupDraft { Name = "Design studio", Mode = mode, Capacity = 14 };
		var wizard = CreateWizard(draft);
		Assert.That((await CreateStep<WorkspaceNameStep>(wizard).OnNextAsync()).IsSuccess, Is.True);
		wizard.Next();
		Assert.That((await CreateStep<WorkspaceModeStep>(wizard).OnNextAsync()).IsSuccess, Is.True);
		var branch = hasReviewers ? new[] { typeof(WorkspaceReviewersStep) } : Array.Empty<Type>();
		Assert.That(wizard.Steps, Is.EqualTo(new[] { typeof(WorkspaceNameStep), typeof(WorkspaceModeStep) }.Concat(branch).Concat(_settingsRoute)),
			"Each step asks one thing, and Team adds its reviewers straight after the mode.");
		wizard.Previous();
		Assert.That(wizard.Model, Is.SameAs(draft));
		Assert.That(draft.Name, Is.EqualTo("Design studio"));
		Assert.That(draft.Capacity, Is.EqualTo(14));
	}

	[Test]
	public async Task ChangingFromTeamToSoloRemovesTheUnusedBranch() {
		var draft = new WorkspaceSetupDraft { Name = "Design studio", Mode = "Team", Reviewers = "Avery" };
		var wizard = CreateWizard(draft);
		wizard.Next();
		await CreateStep<WorkspaceModeStep>(wizard).OnNextAsync();
		wizard.Next();
		Assert.That(wizard.CurrentStep, Is.EqualTo(typeof(WorkspaceReviewersStep)));
		wizard.Previous();
		draft.Mode = "Solo";
		await CreateStep<WorkspaceModeStep>(wizard).OnNextAsync();
		wizard.Next();
		Assert.That(wizard.CurrentStep, Is.EqualTo(typeof(WorkspaceStartingPresetStep)));
		Assert.That(wizard.Steps, Has.None.EqualTo(typeof(WorkspaceReviewersStep)));
		Assert.That(draft.Reviewers, Is.EqualTo("Avery"), "The removed step must not erase the draft if the user later selects Team again.");
	}

	[Test]
	public async Task BackFromPresetDetourReturnsToStartingPresetWithoutChangingValuesOrLeavingDuplicateSteps() {
		var draft = new WorkspaceSetupDraft { Name = "Studio", Mode = "Team", Capacity = 17, Access = WorkspaceSetupDraft.InvitationOnly };
		var wizard = CreateWizard(draft);
		wizard.Next();
		WorkspaceSetupFlow.SetStepsAfterMode(wizard);
		wizard.Next();
		wizard.Next();
		Assert.That(wizard.CurrentStep, Is.EqualTo(typeof(WorkspaceStartingPresetStep)));
		WorkspaceSetupFlow.OpenPresetChooser(wizard);
		Assert.That(wizard.CurrentStep, Is.EqualTo(typeof(WorkspacePresetStep)));
		await CreateStep<WorkspacePresetStep>(wizard).OnPreviousAsync();
		Assert.That(wizard.CurrentStep, Is.EqualTo(typeof(WorkspaceStartingPresetStep)));
		Assert.That(wizard.Steps, Is.EqualTo(new[] { typeof(WorkspaceNameStep), typeof(WorkspaceModeStep), typeof(WorkspaceReviewersStep) }.Concat(_settingsRoute)));
		Assert.That(draft.Capacity, Is.EqualTo(17));
		Assert.That(draft.Access, Is.EqualTo(WorkspaceSetupDraft.InvitationOnly));
		Assert.That(draft.Preset, Is.EqualTo("Custom"));
	}

	[TestCase(0)]
	[TestCase(101)]
	public async Task CapacityValidationKeepsTheCapacityStepAndDraft(int capacity) {
		var draft = new WorkspaceSetupDraft { Name = "Studio", Capacity = capacity };
		var wizard = CreateWizard(draft);
		wizard.Next();
		wizard.Next();
		wizard.Next();
		Assert.That(wizard.CurrentStep, Is.EqualTo(typeof(WorkspaceCapacityStep)));
		var result = await CreateStep<WorkspaceCapacityStep>(wizard).OnNextAsync();
		Assert.That(result.IsSuccess, Is.False);
		Assert.That(wizard.CurrentStep, Is.EqualTo(typeof(WorkspaceCapacityStep)));
		Assert.That(draft.Capacity, Is.EqualTo(capacity));
	}

	[Test]
	public async Task TheStepBeforeTheReviewAsksForAFreshAcknowledgement() {
		var draft = new WorkspaceSetupDraft { Name = "Studio", Acknowledged = true };
		var wizard = CreateWizard(draft);
		Assert.That((await CreateStep<WorkspaceDigestStep>(wizard).OnNextAsync()).IsSuccess, Is.True);
		Assert.That(draft.Acknowledged, Is.False, "Changing a value after reviewing it must be reviewed again.");
	}

	[Test]
	public async Task ReviewRequiresAcknowledgementBeforeTheCompletionSnapshotIsAccepted() {
		var draft = new WorkspaceSetupDraft { Name = "Studio" };
		var wizard = CreateWizard(draft);
		var review = CreateStep<WorkspaceReviewStep>(wizard);
		Assert.That((await review.OnNextAsync()).IsSuccess, Is.False);
		draft.Acknowledged = true;
		Assert.That((await review.OnNextAsync()).IsSuccess, Is.True);
		var snapshot = draft.Copy();
		draft.Name = "Changed draft";
		Assert.That(snapshot.Name, Is.EqualTo("Studio"));
		Assert.That(snapshot, Is.Not.SameAs(draft), "A completion summary must own its values independently of further draft edits.");
	}

	private static TStep CreateStep<TStep>(IBlazorWizard<WorkspaceSetupDraft> wizard)
		where TStep : BlazorWizardStep<WorkspaceSetupDraft>, new() {
		var step = new TStep();
		// These workflow tests invoke step validation without a renderer. Browser tests cover parameter binding and rendered navigation.
#pragma warning disable BL0005
		step.Wizard = wizard;
#pragma warning restore BL0005
		return step;
	}

	private static IBlazorWizard<WorkspaceSetupDraft> CreateWizard(WorkspaceSetupDraft draft) => new BlazorWizardBuilder<WorkspaceSetupDraft>()
		.NewWizard("Workspace Setup")
		.WithModel(draft)
		.AddStep<WorkspaceNameStep>()
		.AddStep<WorkspaceModeStep>()
		.AddStep<WorkspaceStartingPresetStep>()
		.AddStep<WorkspaceCapacityStep>()
		.AddStep<WorkspaceAccessStep>()
		.AddStep<WorkspaceDigestStep>()
		.AddStep<WorkspaceReviewStep>()
		.Build();
}
