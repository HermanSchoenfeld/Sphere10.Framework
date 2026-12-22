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

public sealed record TableBlock : VisualNode {
	public int ColumnCount { get; init; }

	public bool FirstRowIsHeader { get; init; }

	public bool FirstColumnIsHeader { get; init; }

	/// <summary>
	/// The width the author gave each column, in CSS pixels and in the order of the columns. A null entry, a missing trailing entry
	/// and an empty array leave the width of the column to the table. Beside authored widths such a column gets only what its content
	/// needs, so a source with a default width for unsized columns passes it.
	/// </summary>
	public int?[] ColumnWidths { get; init; } = Array.Empty<int?>();

	public TableRowBlock[] Rows { get; init; } = Array.Empty<TableRowBlock>();
}
