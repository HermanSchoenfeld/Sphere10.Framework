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

public class CalloutBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("callout")]
	public Info Callout { get; set; }

	public override BlockType Type => BlockType.Callout;

	public class Info {
		[JsonProperty("rich_text")]
		public IEnumerable<RichTextBase> RichText { get; set; }

		[JsonProperty("icon")]
		public IPageIconRequest Icon { get; set; }

		[JsonProperty("color")]
		public Color? Color { get; set; }

		[JsonProperty("children")]
		public IEnumerable<INonColumnBlockRequest> Children { get; set; }
	}
}
