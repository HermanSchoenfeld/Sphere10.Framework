// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading.Tasks;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>The levels step: which message levels the output receives.</summary>
public partial class LogOutputLevelsWizardScreen : LogOutputWizardScreen {
	public const string NoLevelSelectedMessage = "Select at least one log level.";
	private const LogOptions Levels = LogOptions.DebugEnabled | LogOptions.InfoEnabled | LogOptions.WarningEnabled | LogOptions.ErrorEnabled;

	public LogOutputLevelsWizardScreen() => InitializeComponent();

	private LogOptions SelectedLevels =>
		(_debugCheckBox.Checked ? LogOptions.DebugEnabled : 0)
		| (_infoCheckBox.Checked ? LogOptions.InfoEnabled : 0)
		| (_warningCheckBox.Checked ? LogOptions.WarningEnabled : 0)
		| (_errorCheckBox.Checked ? LogOptions.ErrorEnabled : 0);

	public override Task<Result> Validate() => Task.FromResult(SelectedLevels != 0 ? Result.Success : Result.Error(NoLevelSelectedMessage));

	public override Task OnNext() {
		Model.Options = Model.Options & ~Levels | SelectedLevels;
		return Task.CompletedTask;
	}

	protected override void CopyModelToUI() {
		if (Wizard == null)
			return;
		_debugCheckBox.Checked = Model.Options.HasFlag(LogOptions.DebugEnabled);
		_infoCheckBox.Checked = Model.Options.HasFlag(LogOptions.InfoEnabled);
		_warningCheckBox.Checked = Model.Options.HasFlag(LogOptions.WarningEnabled);
		_errorCheckBox.Checked = Model.Options.HasFlag(LogOptions.ErrorEnabled);
	}
}
