// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

/// <summary>What the user chose when a screen that is about to close asked about its unsaved changes.</summary>
public enum UnsavedChangesAnswer {
	/// <summary>Save the changes, then close the screen.</summary>
	Save,

	/// <summary>Close the screen without saving the changes.</summary>
	Discard,

	/// <summary>Keep the screen open with its changes.</summary>
	Cancel
}
