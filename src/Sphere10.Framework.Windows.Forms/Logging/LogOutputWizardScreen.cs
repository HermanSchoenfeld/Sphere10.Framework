// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

/// <summary>
/// Concrete nongeneric base of the log output wizard's steps, so the WinForms designer can open each of them. Each step is one group box
/// docked to fill the step, holding a table layout, which the wizard measures at its width (<see cref="WizardStepLayout"/>).
/// </summary>
public partial class LogOutputWizardScreen : WinFormsWizardScreen<LogOutputConfiguration> {
	/// <summary>A step publishes its input to the model only in OnNext, after Validate accepts it.</summary>
	public LogOutputWizardScreen() {
		InitializeComponent();
		UpdateModelOnStateChanged = false;
	}
}
