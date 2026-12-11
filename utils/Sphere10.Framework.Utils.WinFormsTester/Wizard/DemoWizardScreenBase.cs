// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Utils.WinFormsTester.Wizard;
using Sphere10.Framework.Windows.Forms;

namespace Sphere10.Framework.Utils.WinFormsTester;

/// <summary>
/// Concrete nongeneric base of the demonstration wizard's steps, so the WinForms designer can open each of them. Each step is one group box
/// docked to fill the step, holding a table layout, which WinFormsWizardScreen measures as that layout's content at the wizard's width.
/// </summary>
public class DemoWizardScreenBase : WinFormsWizardScreen<DemoWizardModel> {
	/// <summary>A step publishes its input to the model only in OnNext, after Validate accepts it.</summary>
	public DemoWizardScreenBase() => UpdateModelOnStateChanged = false;
}
