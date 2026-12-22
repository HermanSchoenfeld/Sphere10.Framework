// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Web.VisualRenderer;

public sealed record DatabaseRow {
	public Metadata Metadata { get; init; } = new();

	/// <summary>Identifies the row for the views and groups that list it. Unique among the rows of its database or source.</summary>
	public string Key { get; init; } = "";

	/// <summary>The title of the row, shown on a card, a list line, a calendar day and a timeline bar.</summary>
	public string Title { get; init; } = "";

	/// <summary>The address of the row's own page, or null when it has none to link to.</summary>
	public string Url { get; init; }

	/// <summary>The icon of the row's page, or null.</summary>
	public Icon Icon { get; init; }

	/// <summary>The address of the cover of the row's page, or null.</summary>
	public string CoverUrl { get; init; }

	/// <summary>
	/// Which part of the cover shows on a card that is less tall than the image: 0 keeps its top in view, 1 its bottom and 0.5 its
	/// middle. Null leaves the choice to the theme.
	/// </summary>
	public double? CoverPosition { get; init; }

	/// <summary>The address of the first image in the content of the row's page, or null.</summary>
	public string ContentImageUrl { get; init; }

	/// <summary>Aligned to DatabaseBlock.Columns; omitted trailing cells render empty.</summary>
	public VisualValue[] Cells { get; init; } = Array.Empty<VisualValue>();
}
