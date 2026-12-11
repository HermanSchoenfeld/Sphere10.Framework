// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using Sphere10.Framework.Application.UI;
using Sphere10.Framework.Web.AspNetCore.Blazor.Wizard;

namespace Sphere10.Framework.Utils.BlazorTester.Showcase.Wizards;

/// <summary>Composes dynamic branches through the framework's shared wizard engine.</summary>
public static class WorkspaceSetupFlow {
	// The steps from the starting preset to the review, each asking one thing.
	private static readonly Type[] _settingsSteps = {
		typeof(WorkspaceCapacityStep), typeof(WorkspaceAccessStep), typeof(WorkspaceDigestStep), typeof(WorkspaceReviewStep)
	};

	/// <summary>Replaces the steps after the mode with the Team branch's reviewers, if chosen, then the preset and settings steps.</summary>
	public static void SetStepsAfterMode(IBlazorWizard<WorkspaceSetupDraft> wizard) {
		Guard.ArgumentNotNull(wizard, nameof(wizard));
		var branch = wizard.Model.Mode == "Team" ? new[] { typeof(WorkspaceReviewersStep) } : Array.Empty<Type>();
		wizard.UpdateSteps(WizardStepUpdateType.ReplaceAllNext, branch.Append(typeof(WorkspaceStartingPresetStep)).Concat(_settingsSteps).ToArray());
	}

	/// <summary>Replaces the steps after the starting preset with the settings steps and the review.</summary>
	public static void SetStepsAfterStartingPreset(IBlazorWizard<WorkspaceSetupDraft> wizard) {
		Guard.ArgumentNotNull(wizard, nameof(wizard));
		wizard.UpdateSteps(WizardStepUpdateType.ReplaceAllNext, _settingsSteps.ToArray());
	}

	/// <summary>Replaces the remaining path with the preset chooser and moves to it.</summary>
	public static void OpenPresetChooser(IBlazorWizard<WorkspaceSetupDraft> wizard) {
		Guard.ArgumentNotNull(wizard, nameof(wizard));
		wizard.UpdateSteps(WizardStepUpdateType.ReplaceAllNext, new[] { typeof(WorkspacePresetStep) });
		wizard.Next();
	}

	/// <summary>Returns from the preset chooser to the starting preset step and restores the remaining path.</summary>
	public static void ReturnFromPresetChooser(IBlazorWizard<WorkspaceSetupDraft> wizard) {
		Guard.ArgumentNotNull(wizard, nameof(wizard));
		wizard.Previous();
		SetStepsAfterStartingPreset(wizard);
	}

	/// <summary>The short Title Case name of a step in the route the demo shows.</summary>
	public static string StepTitle(Type step) {
		Guard.ArgumentNotNull(step, nameof(step));
		return step == typeof(WorkspaceNameStep) ? "Name"
			: step == typeof(WorkspaceModeStep) ? "Mode"
			: step == typeof(WorkspaceReviewersStep) ? "Reviewers"
			: step == typeof(WorkspaceStartingPresetStep) ? "Preset"
			: step == typeof(WorkspacePresetStep) ? "Preset Chooser"
			: step == typeof(WorkspaceCapacityStep) ? "Capacity"
			: step == typeof(WorkspaceAccessStep) ? "Access"
			: step == typeof(WorkspaceDigestStep) ? "Digest"
			: step == typeof(WorkspaceReviewStep) ? "Review"
			: step.Name;
	}
}
