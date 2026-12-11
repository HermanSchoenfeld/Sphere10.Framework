// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

/// <summary>Composes the log output wizard's steps, so every host that configures a log output shows the same wizard.</summary>
public static class LogOutputWizardBuilderExtensions {
	/// <summary>
	/// Adds the Destination, Levels, Message Format and Review steps, each sized to its own content. Choosing File injects the File and
	/// Rolling steps after Destination. <paramref name="applicationAvailable"/> offers the Windows Application Log destination.
	/// </summary>
	public static WinFormsWizardBuilder<LogOutputConfiguration> AddLogOutputSteps(this WinFormsWizardBuilder<LogOutputConfiguration> builder, bool applicationAvailable) {
		Guard.ArgumentNotNull(builder, nameof(builder));
		return builder
			.WithStepSizing(WizardStepSizing.EachStep)
			.AddScreen(new LogOutputDestinationWizardScreen { ApplicationAvailable = applicationAvailable })
			.AddScreen(new LogOutputLevelsWizardScreen())
			.AddScreen(new LogOutputFormattingWizardScreen())
			.AddScreen(new LogOutputReviewWizardScreen());
	}
}
