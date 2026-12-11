// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A property as one view shows it.</summary>
public sealed record DatabaseViewColumn {

	/// <summary>The key of the <see cref="DatabaseColumn"/> shown.</summary>
	public string Key { get; init; } = "";

	/// <summary>The width of the column in a table, in CSS pixels, or null to let the table decide.</summary>
	public int? Width { get; init; }

	/// <summary>Whether a table wraps the text of this column's cells even when the view as a whole does not.</summary>
	public bool Wrap { get; init; }
}
