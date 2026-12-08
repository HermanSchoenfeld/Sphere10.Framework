// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>
/// What a <see cref="ControlRenderingScope"/> holds back over a control tree until its outermost scope ends. <see cref="Redraw"/> stops all
/// native drawing but takes each window's native visibility away, so a scope with it must end before its thread returns to the message loop.
/// <see cref="Paint"/> keeps the windows visible and able to receive input, so a scope with it may span an await, and repaints only what was
/// asked to paint meanwhile.
/// </summary>
[Flags]
public enum RenderingSuppression {
	/// <summary>Suspends layout and lays each control out once when the scope ends.</summary>
	Layout = 1,

	/// <summary>Turns native redraw off (WM_SETREDRAW) and repaints the whole tree once when the scope ends.</summary>
	Redraw = 2,

	/// <summary>Holds each window's paint requests and repaints the area they covered when the scope ends.</summary>
	Paint = 4,

	/// <summary>Layout and native redraw, for an update that ends before the thread returns to the message loop.</summary>
	Default = Layout | Redraw,
}
