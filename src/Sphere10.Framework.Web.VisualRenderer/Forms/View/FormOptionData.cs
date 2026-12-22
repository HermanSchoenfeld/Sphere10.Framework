// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>An option of a choice field of a form: the value it submits and the text it shows.</summary>
public sealed record FormOptionData {
	/// <summary>The value the option submits.</summary>
	public string Value { get; init; } = "";

	/// <summary>The text the option shows.</summary>
	public string Text { get; init; } = "";
}
