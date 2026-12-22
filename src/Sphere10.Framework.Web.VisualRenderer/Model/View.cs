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
/// One view of a database: a layout over some of its rows, in an order, with the properties it shows. The rows and their order are
/// prepared by whoever builds the model, so a renderer filters and sorts nothing.
/// </summary>
/// <remarks>
/// Only the members of the view's <see cref="Layout"/> are read. A view without <see cref="Columns"/> shows every column of its
/// source, and one without <see cref="Rows"/> every row, in the order of the source.
/// </remarks>
public sealed record DatabaseView {

	/// <summary>Identifies the view within its database, for its tab, its panel and a dashboard that places it.</summary>
	public string Key { get; init; } = "";

	/// <summary>The name on the view's tab.</summary>
	public string Name { get; init; } = "";

	/// <summary>How the rows are laid out.</summary>
	public DatabaseViewLayout Layout { get; init; }

	/// <summary>
	/// The key of the <see cref="DatabaseSource"/> the view shows, or null for the columns and rows of the database itself. A view
	/// names another source when it is a linked view or a widget of a dashboard over another database.
	/// </summary>
	public string Source { get; init; }

	/// <summary>The properties the view shows, in its order. Null shows every column of the source.</summary>
	public DatabaseViewColumn[] Columns { get; init; }

	/// <summary>The keys of the rows the view shows, in its order. Null shows every row of the source.</summary>
	public string[] Rows { get; init; }

	/// <summary>
	/// The groups the view divides its rows into, in order: the columns of a board, and the sections of any other layout. Empty for a
	/// view that is not grouped. A grouped view shows the rows of its groups and ignores <see cref="Rows"/>.
	/// </summary>
	public DatabaseViewGroup[] Groups { get; init; } = Array.Empty<DatabaseViewGroup>();

	/// <summary>Whether a table wraps the text of its cells instead of cutting it off.</summary>
	public bool WrapCells { get; init; }

	/// <summary>How the cards of a gallery or board look. Null for the defaults.</summary>
	public DatabaseCard Card { get; init; }

	/// <summary>
	/// The key of the date column that places a record on a calendar, or at which its bar on a timeline starts. A record without a
	/// date there is left out of both.
	/// </summary>
	public string DateColumn { get; init; }

	/// <summary>The key of the date column at which a bar on a timeline ends, or null when the start column holds the whole range.</summary>
	public string EndDateColumn { get; init; }

	/// <summary>How much time a timeline shows at once.</summary>
	public DatabaseTimelineScale TimelineScale { get; init; } = DatabaseTimelineScale.Month;

	/// <summary>Whether a calendar shows one week at a time instead of a month.</summary>
	public bool WeekCalendar { get; init; }

	/// <summary>Whether a calendar shows Saturdays and Sundays.</summary>
	public bool ShowWeekends { get; init; } = true;

	/// <summary>The key of the column that holds the place of each record on a map.</summary>
	public string PlaceColumn { get; init; }

	/// <summary>What a chart draws, already counted and summed. Null for every other layout.</summary>
	public DatabaseChart Chart { get; init; }

	/// <summary>The rows of a dashboard, each placing other views of the same database side by side. Empty for every other layout.</summary>
	public DatabaseDashboardRow[] Dashboard { get; init; } = Array.Empty<DatabaseDashboardRow>();

	/// <summary>
	/// Whether the view only appears inside a dashboard. Such a view gets no tab of its own.
	/// </summary>
	public bool IsWidget { get; init; }

	/// <summary>Where the view can be opened in the application it comes from, or null.</summary>
	public string Url { get; init; }
}
