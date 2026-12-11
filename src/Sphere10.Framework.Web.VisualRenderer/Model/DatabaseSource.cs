// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// The columns and rows of another database that a view of this one shows: the source of a linked view, or of a widget of a
/// dashboard.
/// </summary>
public sealed record DatabaseSource {

	/// <summary>Identifies the source for the views that name it in <see cref="DatabaseView.Source"/>.</summary>
	public string Key { get; init; } = "";

	/// <summary>The properties of the source, in the order of its schema.</summary>
	public DatabaseColumn[] Columns { get; init; } = Array.Empty<DatabaseColumn>();

	/// <summary>Every row of the source a view can show.</summary>
	public DatabaseRow[] Rows { get; init; } = Array.Empty<DatabaseRow>();
}
