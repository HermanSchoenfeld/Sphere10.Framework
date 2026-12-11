// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// The property a view groups its pages by, and how the groups are made and ordered. It serves the groups of a table, the columns
/// and rows of a board, and the category axis and the stacking of a chart.
/// </summary>
public class ViewGroupBy {

	/// <summary>
	/// The type of the property grouped by, such as <c>select</c>, <c>status</c>, <c>person</c>, <c>date</c>, <c>text</c>,
	/// <c>number</c>, <c>checkbox</c>, <c>relation</c> or <c>formula</c>.
	/// </summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The ID of the property grouped by.</summary>
	[JsonProperty("property_id")]
	public string PropertyId { get; set; }

	/// <summary>The name of that property, which Notion adds when it returns a view.</summary>
	[JsonProperty("property_name")]
	public string PropertyName { get; set; }

	/// <summary>The order of the groups.</summary>
	[JsonProperty("sort")]
	public ViewGroupSort Sort { get; set; }

	/// <summary>Whether a group without pages is left out.</summary>
	[JsonProperty("hide_empty_groups")]
	public bool? HideEmptyGroups { get; set; }

	/// <summary>
	/// How values are gathered into groups, for the types that have a choice. For a status it is the text <c>group</c> or
	/// <c>option</c>, for a date <c>relative</c>, <c>day</c>, <c>week</c>, <c>month</c> or <c>year</c>, for a text <c>exact</c> or
	/// <c>alphabet_prefix</c>, and for a formula an object that describes the grouping of the formula's result.
	/// </summary>
	[JsonProperty("group_by")]
	public JToken GroupBy { get; set; }

	/// <summary>The first day of a week of a grouping by week: 0 for Sunday and 1 for Monday.</summary>
	[JsonProperty("start_day_of_week")]
	public int? StartDayOfWeek { get; set; }

	/// <summary>Where the ranges of a grouping by number start.</summary>
	[JsonProperty("range_start")]
	public double? RangeStart { get; set; }

	/// <summary>Where the ranges of a grouping by number end.</summary>
	[JsonProperty("range_end")]
	public double? RangeEnd { get; set; }

	/// <summary>The size of each range of a grouping by number.</summary>
	[JsonProperty("range_size")]
	public double? RangeSize { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
