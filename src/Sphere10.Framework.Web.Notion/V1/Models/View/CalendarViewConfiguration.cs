// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The configuration of a calendar view.</summary>
public class CalendarViewConfiguration : ViewConfiguration {

	/// <inheritdoc />
	public override string Type => ViewType.CalendarValue;

	/// <summary>The ID of the date property that places a page on the calendar.</summary>
	[JsonProperty("date_property_id")]
	public string DatePropertyId { get; set; }

	/// <summary>The name of that property, which Notion adds when it returns a view.</summary>
	[JsonProperty("date_property_name")]
	public string DatePropertyName { get; set; }

	/// <summary>The properties shown on each entry, in order. Null when the view has none of its own.</summary>
	[JsonProperty("properties")]
	public ViewPropertyConfiguration[] Properties { get; set; }

	/// <summary>How much the calendar shows at once: <c>week</c> or <c>month</c>.</summary>
	[JsonProperty("view_range")]
	public string ViewRange { get; set; }

	/// <summary>Whether Saturdays and Sundays are shown.</summary>
	[JsonProperty("show_weekends")]
	public bool? ShowWeekends { get; set; }
}
