// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>A command of the tool bar of <see cref="FormDesignerScreen"/>, for a product that gives the commands its own images.</summary>
public enum FormDesignerCommand {

	/// <summary>Stores the form.</summary>
	Save,

	/// <summary>Drops the changes.</summary>
	Revert,

	/// <summary>Inserts a snippet at the caret.</summary>
	Insert,

	/// <summary>Undoes the last change of the text.</summary>
	Undo,

	/// <summary>Redoes the change of the text that was undone.</summary>
	Redo,

	/// <summary>Draws the preview from the text as it is.</summary>
	RefreshPreview,

	/// <summary>Shows the form as it will print.</summary>
	PrintPreview
}
