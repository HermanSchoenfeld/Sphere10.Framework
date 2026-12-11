// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading.Tasks;

namespace Sphere10.Framework.Utils.WinFormsTester.Wizard;

/// <summary>The No Going Back step: a forward-only step that leaves the retained wizard model unchanged.</summary>
public partial class CantGoBackScreen : DemoWizardScreenBase {
	/// <summary>Creates the complete designable step without activating a wizard.</summary>
	public CantGoBackScreen() => InitializeComponent();

	/// <summary>Restores the model and hides the previous-step action for this step.</summary>
	public override async Task OnPresent() {
		await base.OnPresent();
		if (Wizard != null)
			Wizard.HidePrevious = true;
	}
}
