// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

/// <summary>What a left click on the row that is already selected does in a <see cref="VisualGrid"/> whose clicks select rows (<see cref="VisualGrid.LeftClickToDeselect"/>).</summary>
public enum VisualGridSelectedRowClick {
	/// <summary>The row is deselected.</summary>
	Deselect,

	/// <summary>The row stays selected and is edited: the clicked cell in place when it is editable, otherwise the record through <see cref="VisualGrid.EditSelectedEntity"/>.</summary>
	Edit
}
