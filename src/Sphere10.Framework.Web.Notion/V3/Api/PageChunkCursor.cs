// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The position in a page that is loaded in parts, which Notion returns and expects back unchanged.</summary>
public class PageChunkCursor {

	/// <summary>The path to the next block to load, or an empty array at the end of the page.</summary>
	[JsonProperty("stack")]
	public JArray Stack { get; set; } = [];
}
