// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The order of search results, by a time of the results and a direction.</summary>
public class SearchSort {

	/// <summary>Whether the results run from the earliest time to the latest or the other way, written as <c>ascending</c> or <c>descending</c>.</summary>
	[JsonProperty("direction")]
	[JsonConverter(typeof(StringEnumConverter))]
	public SearchDirection Direction { get; set; }

	/// <summary>The time the results are ordered by. Notion supports <c>last_edited_time</c> alone.</summary>
	[JsonProperty("timestamp")]
	public string Timestamp { get; set; }
}
