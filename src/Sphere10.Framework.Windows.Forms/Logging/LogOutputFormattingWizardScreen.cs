// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading.Tasks;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>The message format step: the detail written with each message.</summary>
public partial class LogOutputFormattingWizardScreen : LogOutputWizardScreen {
	public LogOutputFormattingWizardScreen() => InitializeComponent();

	public override Task OnNext() {
		Model.Options = _exceptionDetailsCheckBox.Checked
			? Model.Options | LogOptions.ExceptionDetailEnabled
			: Model.Options & ~LogOptions.ExceptionDetailEnabled;
		Model.TimestampEnabled = _timestampCheckBox.Checked;
		return Task.CompletedTask;
	}

	protected override void CopyModelToUI() {
		if (Wizard == null)
			return;
		_timestampCheckBox.Checked = Model.TimestampEnabled;
		_exceptionDetailsCheckBox.Checked = Model.Options.HasFlag(LogOptions.ExceptionDetailEnabled);
	}
}
