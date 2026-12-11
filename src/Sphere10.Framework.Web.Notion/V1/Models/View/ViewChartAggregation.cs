// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>What a chart counts or calculates for each of its categories.</summary>
public class ViewChartAggregation {

	/// <summary>
	/// The calculation: <c>count</c>, <c>count_values</c>, <c>sum</c>, <c>average</c>, <c>median</c>, <c>min</c>, <c>max</c>,
	/// <c>range</c>, <c>unique</c>, <c>empty</c>, <c>not_empty</c>, <c>percent_empty</c>, <c>percent_not_empty</c>, <c>checked</c>,
	/// <c>unchecked</c>, <c>percent_checked</c>, <c>percent_unchecked</c>, <c>earliest_date</c>, <c>latest_date</c> or
	/// <c>date_range</c>.
	/// </summary>
	[JsonProperty("aggregator")]
	public string Aggregator { get; set; }

	/// <summary>The ID of the property calculated over. Counting pages needs none.</summary>
	[JsonProperty("property_id")]
	public string PropertyId { get; set; }
}
