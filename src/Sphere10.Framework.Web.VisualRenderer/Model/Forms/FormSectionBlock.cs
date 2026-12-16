// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A group of a form's controls under an optional heading. Its children are the controls, rows of columns among them.</summary>
public sealed record FormSectionBlock : ContainerVisual {
	/// <summary>The heading, or null for a section without one.</summary>
	public string Title { get; init; }

	/// <summary>Text under the heading, with the tokens that quote field values already replaced.</summary>
	public string Description { get; init; }
}
