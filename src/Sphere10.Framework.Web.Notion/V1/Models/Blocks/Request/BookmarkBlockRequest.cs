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

public class BookmarkBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("bookmark")]
	public Info Bookmark { get; set; }

	public override BlockType Type => BlockType.Bookmark;

	public class Info {
		[JsonProperty("url")]
		public string Url { get; set; }

		[JsonProperty("caption")]
		public IEnumerable<RichTextBase> Caption { get; set; }
	}
}
