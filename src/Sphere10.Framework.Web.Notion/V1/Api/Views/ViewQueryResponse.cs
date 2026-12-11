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

/// <summary>A query of a view as Notion returns it when the query is created, with the first page of its results.</summary>
public class ViewQueryResponse {

	/// <summary>The kind of object, as Notion names it.</summary>
	[JsonProperty("object")]
	public string Object { get; set; }

	/// <summary>The ID of the query, which fetches further pages of results and deletes the query.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The ID of the view that was queried.</summary>
	[JsonProperty("view_id")]
	public string ViewId { get; set; }

	/// <summary>When Notion discards the query and its results.</summary>
	[JsonProperty("expires_at")]
	public DateTime ExpiresAt { get; set; }

	/// <summary>How many pages the query found in all.</summary>
	[JsonProperty("total_count")]
	public int TotalCount { get; set; }

	/// <summary>References to the pages of the first page of results.</summary>
	[JsonProperty("results")]
	public IEnumerable<PageReference> Results { get; set; }

	/// <summary>The cursor that fetches the next page of results, or null after the last page.</summary>
	[JsonProperty("next_cursor")]
	public string NextCursor { get; set; }

	/// <summary>Whether more results follow the first page.</summary>
	[JsonProperty("has_more")]
	public bool HasMore { get; set; }
}
