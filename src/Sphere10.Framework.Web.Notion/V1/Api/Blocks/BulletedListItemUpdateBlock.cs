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

/// <summary>The new content of a bulleted list item block.</summary>
public class BulletedListItemUpdateBlock : UpdateBlock {

	/// <summary>The text of the list item.</summary>
	[JsonProperty("bulleted_list_item")]
	public Info BulletedListItem { get; set; }

	/// <summary>The content of a bulleted list item block.</summary>
	public class Info {

		/// <summary>The rich text of the list item.</summary>
		[JsonProperty("rich_text")]
		public IEnumerable<RichTextBaseInput> RichText { get; set; }
	}
}
