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

public class CodeBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("code")]
	public Info Code { get; set; }

	public override BlockType Type => BlockType.Code;

	public class Info {
		[JsonProperty("rich_text")]
		public IEnumerable<RichTextBase> RichText { get; set; }

		[JsonProperty("language")]
		public string Language { get; set; }

		[JsonProperty("caption")]
		public IEnumerable<RichTextBase> Caption { get; set; }
	}
}
