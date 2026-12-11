// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading.Tasks;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>The file step of a file output: the log file and its text encoding.</summary>
public partial class LogOutputFileWizardScreen : LogOutputWizardScreen {
	public LogOutputFileWizardScreen() => InitializeComponent();

	private string SelectedEncodingName => _utf16RadioButton.Checked ? "utf-16" : _asciiRadioButton.Checked ? "ascii" : "utf-8";

	public override Task<Result> Validate() {
		Tools.Exceptions.ExecuteCapturingException(() => {
			var proposed = Model.Clone();
			proposed.FilePath = _fileSelector.Path;
			proposed.EncodingName = SelectedEncodingName;
			proposed.RollingEnabled = false;
			_ = proposed.ValidateAndNormalize();
		}, out var error);
		return Task.FromResult(error == null ? Result.Success : Result.Error(error.ToUserMessage()));
	}

	public override Task OnNext() {
		Model.FilePath = _fileSelector.Path;
		Model.EncodingName = SelectedEncodingName;
		return Task.CompletedTask;
	}

	protected override void CopyModelToUI() {
		if (Wizard == null)
			return;
		_fileSelector.Path = Model.FilePath;
		var encoding = Model.EncodingName?.ToLowerInvariant();
		_utf16RadioButton.Checked = encoding == "utf-16";
		_asciiRadioButton.Checked = encoding == "ascii";
		_utf8RadioButton.Checked = !_utf16RadioButton.Checked && !_asciiRadioButton.Checked;
	}
}
