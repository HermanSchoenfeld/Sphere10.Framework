// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Chooses a page of the results of a view query that was created before.</summary>
public class GetViewQueryResultsRequest {

	/// <summary>The ID of the view that was queried.</summary>
	public string ViewId { get; set; }

	/// <summary>The ID of the query, as returned when it was created.</summary>
	public string QueryId { get; set; }

	/// <summary>The cursor a previous page returned, to continue after that page, or null or empty for the first page.</summary>
	public string StartCursor { get; set; }

	/// <summary>How many results the page holds at most, or null for Notion's default.</summary>
	public int? PageSize { get; set; }
}
