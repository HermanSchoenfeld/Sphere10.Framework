// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The configuration of a timeline view.</summary>
public class TimelineViewConfiguration : ViewConfiguration {

	/// <inheritdoc />
	public override string Type => ViewType.TimelineValue;

	/// <summary>The ID of the date property at which a page's bar starts.</summary>
	[JsonProperty("date_property_id")]
	public string DatePropertyId { get; set; }

	/// <summary>The name of that property, which Notion adds when it returns a view.</summary>
	[JsonProperty("date_property_name")]
	public string DatePropertyName { get; set; }

	/// <summary>The ID of the date property at which the bar ends, or null when the start property holds the whole range.</summary>
	[JsonProperty("end_date_property_id")]
	public string EndDatePropertyId { get; set; }

	/// <summary>The name of that property, which Notion adds when it returns a view.</summary>
	[JsonProperty("end_date_property_name")]
	public string EndDatePropertyName { get; set; }

	/// <summary>The properties shown on each bar, in order. Null when the view has none of its own.</summary>
	[JsonProperty("properties")]
	public ViewPropertyConfiguration[] Properties { get; set; }

	/// <summary>Whether a table stands beside the timeline.</summary>
	[JsonProperty("show_table")]
	public bool? ShowTable { get; set; }

	/// <summary>The columns of that table, in order.</summary>
	[JsonProperty("table_properties")]
	public ViewPropertyConfiguration[] TableProperties { get; set; }

	/// <summary>The zoom of the timeline and the moment it is centred on, or null for the defaults.</summary>
	[JsonProperty("preference")]
	public ViewTimelinePreference Preference { get; set; }

	/// <summary>The relation property whose links are drawn as arrows between bars, or null for none.</summary>
	[JsonProperty("arrows_by")]
	public ViewTimelineArrows ArrowsBy { get; set; }

	/// <summary>Whether the bars take the colour of a property.</summary>
	[JsonProperty("color_by")]
	public bool? ColorBy { get; set; }

	/// <summary>The property the bars are grouped by, which Notion returns but does not take when a view is created.</summary>
	[JsonProperty("group_by")]
	public ViewGroupBy GroupBy { get; set; }
}
