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

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The outcome of one reducer of a collection query: the rows it selected, or the number it counted.</summary>
public class ReducerResult {

	/// <summary>The kind of reducer: <c>results</c>, <c>aggregation</c> or <c>groups</c>.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The IDs of the rows a <c>results</c> reducer selected, in the view's order.</summary>
	[JsonProperty("blockIds")]
	public string[] BlockIds { get; set; }

	/// <summary>Whether more rows match than the query's limit let through.</summary>
	[JsonProperty("hasMore")]
	public bool HasMore { get; set; }

	/// <summary>The number of rows that match, when Notion states it.</summary>
	[JsonProperty("total")]
	public int? Total { get; set; }

	/// <summary>The value an <c>aggregation</c> reducer worked out.</summary>
	[JsonProperty("aggregationResult")]
	public JToken AggregationResult { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
