// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>How a choice field of a form shows its options.</summary>
public enum FormChoiceKind {
	/// <summary>A drop-down list of which one option is chosen.</summary>
	DropDown,

	/// <summary>Radio buttons of which one is chosen.</summary>
	Radio,

	/// <summary>Check boxes of which any number are ticked.</summary>
	Check
}
