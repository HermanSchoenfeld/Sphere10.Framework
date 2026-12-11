// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>The review step: the output as it will open, and whether it is remembered after close.</summary>
public partial class LogOutputReviewWizardScreen : LogOutputWizardScreen {
	// The review shows a whole description, File through Remember After Close, with a line to spare.
	private const int DetailLines = 9;

	public LogOutputReviewWizardScreen() {
		InitializeComponent();
	}

	public override int? MeasureHeight(int width) {
		WizardStepLayout.FitLines(_detailsTextBox, DetailLines);
		return base.MeasureHeight(width);
	}

	public override Task OnNext() {
		Model.RememberAfterClose = _rememberAfterCloseCheckBox.Checked;
		return Task.CompletedTask;
	}

	protected override void CopyModelToUI() {
		if (Wizard == null)
			return;
		_rememberAfterCloseCheckBox.Checked = Model.RememberAfterClose;
		ShowDetails();
	}

	private void RememberAfterCloseChanged(object sender, EventArgs e) => ShowDetails();

	// The description reflects the checkbox before Finish publishes it to the model.
	private void ShowDetails() {
		if (Wizard == null)
			return;
		var proposed = Model.Clone();
		proposed.RememberAfterClose = _rememberAfterCloseCheckBox.Checked;
		_detailsTextBox.Text = proposed.Describe();
	}
}
