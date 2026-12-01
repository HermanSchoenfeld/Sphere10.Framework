// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>
/// A screen's status line: one line along the bottom of the screen that says what the screen shows, such as how many rows it read and
/// when, or what its background work is doing meanwhile. Drop it on a screen in the designer and assign it to
/// <see cref="ApplicationScreen.StatusLine"/>; the screen keeps it showing its activity's displayed status.
/// </summary>
/// <remarks>It docks to the bottom of the screen, is 27 logical pixels high and ends a text too long for it with an ellipsis. It never
/// carries an error or a hint: the screen reports errors in the application's error dialog and disables a command until it can run.
/// </remarks>
public class ScreenStatusLine : Label {
	/// <summary>Creates a status line docked to the bottom of its screen.</summary>
	public ScreenStatusLine() {
		// One line of text, centred vertically and cut with an ellipsis.
		AutoEllipsis = true;
		Dock = DockStyle.Bottom;
		TextAlign = ContentAlignment.MiddleLeft;
	}

	/// <summary>The status line docks to the bottom of its screen.</summary>
	[DefaultValue(DockStyle.Bottom)]
	public override DockStyle Dock {
		get => base.Dock;
		set => base.Dock = value;
	}

	/// <summary>The text sits at the left, centred vertically.</summary>
	[DefaultValue(ContentAlignment.MiddleLeft)]
	public override ContentAlignment TextAlign {
		get => base.TextAlign;
		set => base.TextAlign = value;
	}

	/// <summary>The status line's height, 27 logical pixels, as the diagnostic screens' status bar had.</summary>
	protected override Size DefaultSize => new(200, 27);

	/// <summary>A 3 pixel border around the text.</summary>
	protected override Padding DefaultPadding => new(3);
}
