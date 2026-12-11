// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The zoom of a timeline view and the moment it is centred on.</summary>
public class ViewTimelinePreference {

	/// <summary>
	/// How much time the timeline shows at once: <c>hours</c>, <c>day</c>, <c>week</c>, <c>bi_week</c>, <c>month</c>, <c>quarter</c>,
	/// <c>year</c> or <c>5_years</c>.
	/// </summary>
	[JsonProperty("zoom_level")]
	public string ZoomLevel { get; set; }

	/// <summary>The moment in the middle of the timeline, in milliseconds since 1 January 1970 UTC.</summary>
	[JsonProperty("center_timestamp")]
	public long? CenterTimestamp { get; set; }
}
