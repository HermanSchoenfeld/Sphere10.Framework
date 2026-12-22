// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>When a control of a form is shown.</summary>
public enum FormDisplayPolicy {

	/// <summary>The control is always shown.</summary>
	Always,

	/// <summary>The control is never shown. A hidden field still carries its value.</summary>
	Hidden,

	/// <summary>The control is left out of a read-only view when it holds no value.</summary>
	HiddenWhenEmpty
}
