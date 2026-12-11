// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The configuration of a table view.</summary>
public class TableViewConfiguration : ViewConfiguration {

	/// <inheritdoc />
	public override string Type => ViewType.TableValue;

	/// <summary>The columns of the table, in order, each saying whether it is shown and how wide it is. Null when the view has none of its own.</summary>
	[JsonProperty("properties")]
	public ViewPropertyConfiguration[] Properties { get; set; }

	/// <summary>The property the rows are grouped by, or null for a table without groups.</summary>
	[JsonProperty("group_by")]
	public ViewGroupBy GroupBy { get; set; }

	/// <summary>How sub-items are nested under their parents, or null for the defaults.</summary>
	[JsonProperty("subtasks")]
	public ViewSubtasks Subtasks { get; set; }

	/// <summary>Whether the cells wrap their text.</summary>
	[JsonProperty("wrap_cells")]
	public bool? WrapCells { get; set; }

	/// <summary>The index of the last column that stays in place while the table scrolls sideways, or -1 for none.</summary>
	[JsonProperty("frozen_column_index")]
	public int? FrozenColumnIndex { get; set; }

	/// <summary>Whether lines are drawn between the columns.</summary>
	[JsonProperty("show_vertical_lines")]
	public bool? ShowVerticalLines { get; set; }
}
