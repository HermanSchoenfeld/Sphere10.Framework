// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>A query over the meeting notes blocks of the workspace, sent as the body. A member that is null is left out of it.</summary>
public class QueryMeetingNotesRequest {

	/// <summary>The criteria a meeting notes block must meet, in the form Notion documents for this query, or null for every block.</summary>
	[JsonProperty("filter")]
	public object Filter { get; set; }

	/// <summary>The order of the results, in the form Notion documents for this query, or null for Notion's own order.</summary>
	[JsonProperty("sort")]
	public object Sort { get; set; }

	/// <summary>How many results the query returns at most, or null for Notion's default of 100.</summary>
	[JsonProperty("limit")]
	public int? Limit { get; set; }

	/// <summary>The <c>next_cursor</c> of the previous response, to continue after that page, or null for the first page.</summary>
	[JsonProperty("start_cursor")]
	public string StartCursor { get; set; }

	/// <summary>How many blocks a page holds at most, up to 100, or null for Notion's default.</summary>
	[JsonProperty("page_size")]
	public int? PageSize { get; set; }
}
