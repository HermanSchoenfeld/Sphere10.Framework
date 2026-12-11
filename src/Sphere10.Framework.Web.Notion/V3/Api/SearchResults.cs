// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The reply of a search: the matches in order, and the records of the blocks they are.</summary>
public class SearchResults {

	/// <summary>The records of the matching blocks and of the pages that hold them.</summary>
	[JsonProperty("recordMap")]
	public RecordMap RecordMap { get; set; }

	/// <summary>The matches, best or newest first as the request's sort asked.</summary>
	[JsonProperty("results")]
	public SearchResult[] Results { get; set; } = [];

	/// <summary>How many blocks match in all, of which <see cref="Results"/> holds the first.</summary>
	[JsonProperty("total")]
	public int Total { get; set; }
}
