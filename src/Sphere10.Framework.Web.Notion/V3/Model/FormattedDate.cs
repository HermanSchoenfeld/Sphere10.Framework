// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>A date, a date with a time, or a range of either, as the value of a date mention or a date column.</summary>
public class FormattedDate {

	/// <summary>The form of the value: <c>date</c>, <c>datetime</c>, <c>daterange</c> or <c>datetimerange</c>.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The date, or the first date of a range, as <c>yyyy-MM-dd</c>.</summary>
	[JsonProperty("start_date")]
	public string StartDate { get; set; }

	/// <summary>The time of the start as <c>HH:mm</c>, for the forms with a time.</summary>
	[JsonProperty("start_time")]
	public string StartTime { get; set; }

	/// <summary>The last date of a range, as <c>yyyy-MM-dd</c>.</summary>
	[JsonProperty("end_date")]
	public string EndDate { get; set; }

	/// <summary>The time of the end as <c>HH:mm</c>, for a range with times.</summary>
	[JsonProperty("end_time")]
	public string EndTime { get; set; }

	/// <summary>How the date is shown, such as <c>relative</c> or <c>MM/DD/YYYY</c>.</summary>
	[JsonProperty("date_format")]
	public string DateFormat { get; set; }

	/// <summary>The IANA time zone the times are in.</summary>
	[JsonProperty("time_zone")]
	public string TimeZone { get; set; }
}
