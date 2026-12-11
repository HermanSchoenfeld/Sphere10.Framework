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
using Newtonsoft.Json.Converters;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Names a data source and chooses which of its pages to list, in what order, with which properties, and which page of the results.
/// The request is sent as the body without the ID and the properties to return, and a member that is null is left out.
/// </summary>
public class QueryDataSourceRequest : IPaginationParameters {

	/// <summary>The ID of the data source to query. It travels in the address, not in the body.</summary>
	[JsonIgnore]
	public string DataSourceId { get; set; }

	/// <summary>
	/// The only properties to return for each result, or null for all of them. Each one travels as a <c>filter_properties</c>
	/// parameter of the query string, not in the body.
	/// </summary>
	[JsonIgnore]
	public IEnumerable<string> FilterProperties { get; set; }

	/// <summary>The sorts to order the results by, the first one deciding first, or null for Notion's order.</summary>
	[JsonProperty("sorts")]
	public IEnumerable<Sort> Sorts { get; set; }

	/// <summary>The filter the results must match, or null for every result.</summary>
	[JsonProperty("filter")]
	public Filter Filter { get; set; }

	/// <summary>The cursor a previous page returned, to continue after that page, or null for the first page.</summary>
	[JsonProperty("start_cursor")]
	public string StartCursor { get; set; }

	/// <summary>How many results the page holds at most, up to 100, or null for Notion's default.</summary>
	[JsonProperty("page_size")]
	public int? PageSize { get; set; }

	/// <summary>The earlier name of <see cref="InTrash"/>, which Notion deprecated in API version 2026-03-11.</summary>
	[Obsolete("Use InTrash instead. The 'archived' field is deprecated as of Notion API version 2026-03-11.")]
	[JsonProperty("archived")]
	public bool? Archived { get; set; }

	/// <summary>Whether to list the results that are in the trash, or null for Notion's default.</summary>
	[JsonProperty("in_trash")]
	public bool? InTrash { get; set; }

	/// <summary>
	/// Limits the results to pages or to data sources, or null for both. Only a wiki holds data sources, so an ordinary database
	/// returns pages either way.
	/// </summary>
	[JsonProperty("result_type")]
	[JsonConverter(typeof(StringEnumConverter))]
	public QueryResultType? ResultType { get; set; }
}
