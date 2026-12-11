// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>A search of the workspace as Notion's own quick find runs it.</summary>
public class SearchRequest {

	/// <summary>The page to search below, as an ID or address. Null searches the workspace of <see cref="SpaceId"/>.</summary>
	public string AncestorId { get; set; }

	/// <summary>The workspace to search when no ancestor is given.</summary>
	public string SpaceId { get; set; }

	/// <summary>The text to find, or the empty string for everything the filters allow.</summary>
	public string Query { get; set; } = string.Empty;

	/// <summary>The most results to return.</summary>
	public int Limit { get; set; } = 20;

	/// <summary>What the results are ordered by.</summary>
	public SearchSort Sort { get; set; } = new();

	/// <summary>What the results must match besides the text.</summary>
	public SearchFilters Filters { get; set; } = new();
}
