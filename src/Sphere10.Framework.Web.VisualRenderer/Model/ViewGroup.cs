// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>The rows of a view that share a value: a column of a board, or a section of another layout.</summary>
public sealed record DatabaseViewGroup {

	/// <summary>The heading of the group, such as the name of the option the rows share.</summary>
	public string Label { get; init; } = "";

	/// <summary>The colour of the group's heading.</summary>
	public Color Color { get; init; }

	/// <summary>The keys of the rows in the group, in the view's order.</summary>
	public string[] Rows { get; init; } = Array.Empty<string>();
}
