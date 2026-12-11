// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>One match of a search.</summary>
public class SearchResult {

	/// <summary>The ID of the matching block, whose record is in <see cref="SearchResults.RecordMap"/>.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>Whether the match is a page a reader can navigate to, rather than a block inside one.</summary>
	[JsonProperty("isNavigable")]
	public bool IsNavigable { get; set; }

	/// <summary>How well the block matches the text.</summary>
	[JsonProperty("score")]
	public double Score { get; set; }

	/// <summary>The matching text with the match marked, or null when the search had no text.</summary>
	[JsonProperty("highlight")]
	public SearchHighlight Highlight { get; set; }
}
