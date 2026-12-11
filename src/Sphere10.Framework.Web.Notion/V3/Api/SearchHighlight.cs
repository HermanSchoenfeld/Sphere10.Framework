// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The text of a search match, with the matching words wrapped in <c>&lt;gzkNfoUU&gt;</c> markers as Notion sends them.</summary>
public class SearchHighlight {

	/// <summary>The titles of the pages above the match, joined into a path.</summary>
	[JsonProperty("pathText")]
	public string PathText { get; set; }

	/// <summary>The matching text.</summary>
	[JsonProperty("text")]
	public string Text { get; set; }
}
