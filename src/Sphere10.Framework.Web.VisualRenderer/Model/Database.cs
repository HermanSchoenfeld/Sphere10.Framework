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

/// <summary>
/// A database: its properties, its rows and the views that show them. Without views it is drawn as one table of every column and row.
/// </summary>
public sealed record DatabaseBlock : VisualNode {

	/// <summary>The name of the database, shown above its views, or empty to show none.</summary>
	public string Title { get; init; } = "";

	/// <summary>The icon beside the name, or null.</summary>
	public Icon Icon { get; init; }

	/// <summary>The properties of the database, in the order of its schema.</summary>
	public DatabaseColumn[] Columns { get; init; } = Array.Empty<DatabaseColumn>();

	/// <summary>Every row of the database a view can show.</summary>
	public DatabaseRow[] Rows { get; init; } = Array.Empty<DatabaseRow>();

	/// <summary>
	/// The views of the database, in the order of their tabs. The first is the one shown when the page opens. Empty draws one table of
	/// every column and row.
	/// </summary>
	public DatabaseView[] Views { get; init; } = Array.Empty<DatabaseView>();

	/// <summary>The columns and rows of other databases that views of this one show.</summary>
	public DatabaseSource[] Sources { get; init; } = Array.Empty<DatabaseSource>();
}
