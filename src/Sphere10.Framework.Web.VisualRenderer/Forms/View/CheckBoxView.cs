// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A single yes or no of a form. Its value is 1 when it is ticked and 0 when it is not, and a required one has to be ticked.</summary>
public sealed record FormCheckBoxBlock : FormFieldBlock {
	/// <summary>Whether the box is ticked.</summary>
	public bool Checked { get; init; }

	/// <summary>The answer as words, such as Yes or No, which a form drawn as answers shows.</summary>
	public string DisplayText { get; init; } = "";
}
