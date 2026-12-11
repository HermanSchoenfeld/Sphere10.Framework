// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// What one view of a database shows: the columns, rows and groups that the keys of the view name, looked up in the database or in
/// the source the view shows. A key that names nothing is left out, so a renderer draws what is there. Nothing is filtered or sorted:
/// the rows are those the view lists, in its order.
/// </summary>
public sealed class DatabaseViewContent {

	/// <summary>Every column of the source, shown by the view or not, with its place in the cells of a row.</summary>
	private readonly Column[] _sourceColumns;

	/// <summary>Looks up what a view of a database shows.</summary>
	/// <param name="database">The database.</param>
	/// <param name="view">The view, one of the database's own.</param>
	public DatabaseViewContent(DatabaseBlock database, DatabaseView view) {
		ArgumentNullException.ThrowIfNull(database);
		ArgumentNullException.ThrowIfNull(view);
		Database = database;
		View = view;

		// A view shows the database itself or another source that the database holds. A source that is not there shows nothing.
		var source = view.Source == null ? null : database.Sources.FirstOrDefault(item => item.Key == view.Source);
		var columns = view.Source == null ? database.Columns : source?.Columns ?? [];
		var rows = view.Source == null ? database.Rows : source?.Rows ?? [];
		_sourceColumns = columns.Select((column, index) => new Column(column, index, null, false)).ToArray();

		// The view shows its own columns in its own order, or every column of the source.
		Columns = view.Columns == null
			? _sourceColumns
			: view.Columns
				.Select(shown => (Shown: shown, Found: FindColumn(shown.Key)))
				.Where(item => item.Found != null)
				.Select(item => item.Found with { Width = item.Shown.Width, Wrap = item.Shown.Wrap })
				.ToArray();

		// A key names the first row that has it. A row without a key is only shown by a view that shows every row, and a missing key
		// names no row.
		var rowsByKey = rows.Where(row => !row.Key.IsNullOrEmpty()).Distinct(row => row.Key).ToDictionary(row => row.Key, StringComparer.Ordinal);
		Groups = view.Groups
			.Select(group => new Group(group, group.Rows.Where(key => key != null && rowsByKey.ContainsKey(key)).Select(key => rowsByKey[key]).ToArray()))
			.ToArray();

		// A grouped view shows the rows of its groups.
		Rows = Groups.Length > 0
			? Groups.SelectMany(group => group.Rows).ToArray()
			: view.Rows == null
				? rows
				: view.Rows.Where(key => key != null && rowsByKey.ContainsKey(key)).Select(key => rowsByKey[key]).ToArray();
	}

	/// <summary>The database the view belongs to.</summary>
	public DatabaseBlock Database { get; }

	/// <summary>The view.</summary>
	public DatabaseView View { get; }

	/// <summary>The columns the view shows, in its order.</summary>
	public Column[] Columns { get; }

	/// <summary>The rows the view shows, in its order. In a grouped view they are the rows of its groups, one group after the other.</summary>
	public DatabaseRow[] Rows { get; }

	/// <summary>The groups of the view with their rows, in order. Empty for a view that is not grouped.</summary>
	public Group[] Groups { get; }

	/// <summary>Finds a column of the view's source by its key, whether the view shows it or not. Returns null when there is none.</summary>
	/// <param name="key">The key of the column, or null.</param>
	public Column FindColumn(string key)
		=> key.IsNullOrEmpty() ? null : _sourceColumns.FirstOrDefault(column => column.Definition.Key == key);

	/// <summary>Returns the value a row has in a column, which is empty when the row has no cell for it.</summary>
	/// <param name="row">The row.</param>
	/// <param name="column">The column.</param>
	public VisualValue GetCell(DatabaseRow row, Column column) {
		ArgumentNullException.ThrowIfNull(row);
		ArgumentNullException.ThrowIfNull(column);
		return column.Index < row.Cells.Length ? row.Cells[column.Index] ?? new EmptyValue() : new EmptyValue();
	}

	#region Inner Types

	/// <summary>A column as a view shows it.</summary>
	/// <param name="Definition">The column of the source.</param>
	/// <param name="Index">The place of the column's value in the cells of a row.</param>
	/// <param name="Width">The width the view gives the column in a table, in CSS pixels, or null.</param>
	/// <param name="Wrap">Whether a table wraps the text of the column's cells.</param>
	public sealed record Column(DatabaseColumn Definition, int Index, int? Width, bool Wrap);

	/// <summary>A group of a view with the rows it holds.</summary>
	/// <param name="Definition">The group of the view.</param>
	/// <param name="Rows">The rows of the group, in the view's order.</param>
	public sealed record Group(DatabaseViewGroup Definition, DatabaseRow[] Rows);

	#endregion
}
