// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The reply of the calls that return records: the records, and for a page loaded in parts, where the next part starts.</summary>
public class PageChunk {

	/// <summary>The records the call returned.</summary>
	[JsonProperty("recordMap")]
	public RecordMap RecordMap { get; set; }

	/// <summary>Where the next part of a page starts. An empty stack means the page is complete.</summary>
	[JsonProperty("cursor")]
	public PageChunkCursor Cursor { get; set; }
}
