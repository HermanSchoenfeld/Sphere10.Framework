// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     Date property value object.
/// </summary>
public class DatePropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Date;

	/// <summary>
	///     Date
	/// </summary>
	[JsonProperty("date", NullValueHandling = NullValueHandling.Include)]
	public Date Date { get; set; }
}

/// <summary>
///     Date value object.
/// </summary>
[JsonConverter(typeof(DateCustomConverter))]
public class Date {
	/// <summary>
	///     Start date with optional time.
	/// </summary>
	[JsonProperty("start")]
	[JsonConverter(typeof(IsoDateTimeConverter))]
	public DateTimeOffset? Start { get; set; }

	/// <summary>
	///     End date with optional time.
	/// </summary>
	[JsonProperty("end")]
	[JsonConverter(typeof(IsoDateTimeConverter))]
	public DateTimeOffset? End { get; set; }

	/// <summary>
	///     Optional time zone information for start and end. Possible values are extracted from the IANA database and they are
	///     based on the time zones from Moment.js.
	/// </summary>
	[JsonProperty("time_zone")]
	public string TimeZone { get; set; }

	/// <summary>
	///     Whether to include time
	/// </summary>
	[JsonIgnore]
	public bool IncludeTime { get; set; } = true;
}
