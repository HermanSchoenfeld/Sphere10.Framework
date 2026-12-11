// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>
/// Measures wizard steps laid out as the wizard guideline asks: one group box docked to fill the step, holding one table layout, as tall as
/// that layout's content at the wizard's width. <see cref="WinFormsWizardScreen{T}.MeasureHeight"/> uses it by default, and the line helpers
/// fix the height of content the layout cannot measure before the step is shown.
/// </summary>
public static class WizardStepLayout {
	/// <summary>
	/// The step's padding, its group box's caption and borders, and the group's table layout's preferred height at <paramref name="width"/>;
	/// null when the step is not one group box holding a table layout. The layout measures an AutoSize control by its preferred size and any
	/// other control by its current size, which its MinimumSize can raise.
	/// </summary>
	public static int? MeasureHeight(Control step, int width) {
		var group = step.Controls.OfType<GroupBox>().SingleOrDefault();
		var layout = group?.Controls.OfType<TableLayoutPanel>().SingleOrDefault();
		if (layout == null)
			return null;
		var display = group.DisplayRectangle;
		var chrome = new Size(group.Width - display.Width, group.Height - display.Height);
		return step.Padding.Vertical + chrome.Height + layout.GetPreferredSize(new Size(width - step.Padding.Horizontal - chrome.Width, 0)).Height;
	}

	/// <summary>
	/// Sizes a multiline text box to <paramref name="lines"/> lines, so the layout measures it by that height rather than by a preferred height
	/// that changes once its row fills. PreferredHeight is one line with the box's border and, unlike Height less ClientSize.Height, is known
	/// before the box's handle exists.
	/// </summary>
	public static void FitLines(TextBox box, int lines) {
		box.AutoSize = false;
		var height = (lines - 1) * box.Font.Height + box.PreferredHeight;
		box.MinimumSize = new Size(0, height);
		box.Height = height;
	}

	/// <summary>Reserves <paramref name="lines"/> lines for a label whose text changes with the step's choices after the step is measured.</summary>
	public static void ReserveLines(Label label, int lines) => label.MinimumSize = new Size(0, lines * label.Font.Height + label.Padding.Vertical);
}
