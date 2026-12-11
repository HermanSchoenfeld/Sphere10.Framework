// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Utils.WinFormsTester.Wizard;

/// <summary>The Review step: the session's name and age as Label: Value lines, finished by Finish.</summary>
public partial class ConfirmScreen : DemoWizardScreenBase {
	/// <summary>Creates the complete designable step without activating a wizard.</summary>
	public ConfirmScreen() => InitializeComponent();

	// Restore the retained model when this step is presented again.
	protected override void CopyModelToUI() {
		if (Wizard == null)
			return;
		_nameValueLabel.Text = Model.Name;
		_ageValueLabel.Text = Model.Age?.ToString() ?? string.Empty;
	}
}
