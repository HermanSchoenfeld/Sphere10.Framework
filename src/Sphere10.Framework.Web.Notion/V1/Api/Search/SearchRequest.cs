// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// A search over the pages and data sources shared with the integration, sent as the body. A member that is null is left out of it.
/// </summary>
public class SearchRequest : IPaginationParameters {

	/// <summary>The text that the titles of pages and data sources are compared against, or null to match every title.</summary>
	[JsonProperty("query")]
	public string Query { get; set; }

	/// <summary>The order of the results, or null for the most recently edited first.</summary>
	[JsonProperty("sort")]
	public SearchSort Sort { get; set; }

	/// <summary>Limits the results to pages alone or to data sources alone, or null for both.</summary>
	[JsonProperty("filter")]
	public SearchFilter Filter { get; set; }

	/// <summary>The cursor a previous page returned, to continue after that page, or null for the first page.</summary>
	[JsonProperty("start_cursor")]
	public string StartCursor { get; set; }

	/// <summary>How many results the page holds at most, or null for Notion's default.</summary>
	[JsonProperty("page_size")]
	public int? PageSize { get; set; }
}
