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

/// <summary>A property as one view shows it: whether it is visible, and how.</summary>
public class ViewPropertyConfiguration {

	/// <summary>The ID of the property. A request may give its name instead.</summary>
	[JsonProperty("property_id")]
	public string PropertyId { get; set; }

	/// <summary>The name of the property, which Notion adds when it returns a view.</summary>
	[JsonProperty("property_name")]
	public string PropertyName { get; set; }

	/// <summary>Whether the view shows the property.</summary>
	[JsonProperty("visible")]
	public bool? Visible { get; set; }

	/// <summary>The width of the property's column in a table, in pixels.</summary>
	[JsonProperty("width")]
	public int? Width { get; set; }

	/// <summary>Whether the property's text wraps.</summary>
	[JsonProperty("wrap")]
	public bool? Wrap { get; set; }

	/// <summary>How a status property is shown: <c>select</c> or <c>checkbox</c>.</summary>
	[JsonProperty("status_show_as")]
	public string StatusShowAs { get; set; }

	/// <summary>How much of a card's line the property takes: <c>full_line</c> or <c>inline</c>.</summary>
	[JsonProperty("card_property_width_mode")]
	public string CardPropertyWidthMode { get; set; }

	/// <summary>
	/// How a date is written: <c>full</c>, <c>short</c>, <c>month_day_year</c>, <c>day_month_year</c>, <c>year_month_day</c> or
	/// <c>relative</c>.
	/// </summary>
	[JsonProperty("date_format")]
	public string DateFormat { get; set; }

	/// <summary>How a time is written: <c>12_hour</c>, <c>24_hour</c> or <c>hidden</c>.</summary>
	[JsonProperty("time_format")]
	public string TimeFormat { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
