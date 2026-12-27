// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

/// <summary>Which left click starts editing an editable cell of a <see cref="VisualGrid"/> in place.</summary>
/// <remarks><b>F2</b> edits in both editing modes. So does a double-click on an editable cell while <see cref="VisualGrid.LeftClickToDeselect"/>
/// is on, which is the default; with it off a double-click opens the row's record instead and edits no cell. A double-click whose first
/// click has edited the cell already edits it once.</remarks>
public enum VisualGridCellEditMode {
	/// <summary>Cells are not edited in place.</summary>
	None,

	/// <summary>The first click on a row selects it, and a click on an editable cell of the selected row then edits that cell.</summary>
	ClickCellOfSelectedRow,

	/// <summary>A click on an editable cell selects its row and edits the cell at once.</summary>
	ClickCellDirectly
}
