// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class TimestampCreatedTimeFilter : Filter {
	public TimestampCreatedTimeFilter(
		DateTime? equal = null,
		DateTime? before = null,
		DateTime? after = null,
		DateTime? onOrBefore = null,
		DateTime? onOrAfter = null,
		Dictionary<string, object> pastWeek = null,
		Dictionary<string, object> pastMonth = null,
		Dictionary<string, object> pastYear = null,
		Dictionary<string, object> nextWeek = null,
		Dictionary<string, object> nextMonth = null,
		Dictionary<string, object> nextYear = null,
		bool? isEmpty = null,
		bool? isNotEmpty = null) {
		CreatedTime = new DateFilter.Condition(
			equal,
			before,
			after,
			onOrBefore,
			onOrAfter,
			pastWeek,
			pastMonth,
			pastYear,
			nextWeek,
			nextMonth,
			nextYear,
			isEmpty,
			isNotEmpty
		);
	}

	[JsonProperty("timestamp")]
	public string Timestamp => "created_time";

	[JsonProperty("created_time")]
	public DateFilter.Condition CreatedTime { get; set; }
}
