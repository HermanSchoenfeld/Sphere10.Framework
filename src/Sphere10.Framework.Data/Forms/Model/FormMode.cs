// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>What a bound form is for.</summary>
public enum FormMode {

	/// <summary>An empty form for a new submission, holding only the default values of its definition.</summary>
	New,

	/// <summary>A form that holds the values of an earlier submission and can be changed.</summary>
	Edit,

	/// <summary>A read-only view of a submission, which leaves out hidden controls and empty ones that ask for it.</summary>
	View
}
