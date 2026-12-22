// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>The pair of words a read-only view shows for a ticked and an unticked check box.</summary>
public enum FormCheckBoxDisplayConvention {

	/// <summary>Yes and No.</summary>
	YesNo,

	/// <summary>True and False.</summary>
	TrueFalse,

	/// <summary>Open and Closed.</summary>
	OpenClosed,

	/// <summary>Enabled and Disabled.</summary>
	EnabledDisabled,

	/// <summary>On and Off.</summary>
	OnOff,

	/// <summary>One and Zero.</summary>
	OneZero,

	/// <summary>Activated and Deactivated.</summary>
	ActivatedDeactivated
}
