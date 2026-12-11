// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>A page of the workspace's custom emojis.</summary>
public class ListEmojisResponse : PaginatedList<CustomEmoji> {

	/// <summary>The member Notion adds to a list of custom emojis, which holds nothing.</summary>
	[JsonProperty("custom_emoji")]
	public Dictionary<string, object> CustomEmoji { get; set; }
}
