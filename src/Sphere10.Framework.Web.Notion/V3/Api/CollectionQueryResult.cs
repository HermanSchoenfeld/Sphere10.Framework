// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// Which rows a view of a database shows. An ungrouped view has one reducer, <see cref="ResultsReducer"/>, and a grouped view one
/// per group besides the reducer that lists the groups.
/// </summary>
public class CollectionQueryResult {

	/// <summary>The reducer of an ungrouped view, which lists every row the view shows.</summary>
	public const string ResultsReducer = "collection_group_results";

	/// <summary>The kind of result, normally <c>reducer</c>.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The outcome of each reducer the query asked for, by the reducer's name.</summary>
	[JsonProperty("reducerResults")]
	public Dictionary<string, ReducerResult> ReducerResults { get; set; }

	/// <summary>The number of rows in the database when Notion states it.</summary>
	[JsonProperty("sizeHint")]
	public int? SizeHint { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }

	/// <summary>The IDs of every row the view shows, in order and once each, whatever its grouping.</summary>
	[JsonIgnore]
	public string[] BlockIds => ReducerResults?.Values.Where(reducer => reducer?.BlockIds != null).SelectMany(reducer => reducer.BlockIds).Distinct().ToArray() ?? [];
}
