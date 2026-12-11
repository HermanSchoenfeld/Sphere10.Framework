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

/// <summary>The new content of a bookmark block.</summary>
public class BookmarkUpdateBlock : IUpdateBlock {

	/// <summary>The link and the caption of the bookmark.</summary>
	[JsonProperty("bookmark")]
	public Info Bookmark { get; set; }

	/// <inheritdoc />
	[JsonProperty("in_trash")]
	public bool InTrash { get; set; }

	/// <summary>The content of a bookmark block.</summary>
	public class Info {

		/// <summary>The address the bookmark links to.</summary>
		[JsonProperty("url")]
		public string Url { get; set; }

		/// <summary>The caption shown under the bookmark.</summary>
		[JsonProperty("caption")]
		public IEnumerable<RichTextBaseInput> Caption { get; set; }
	}
}
