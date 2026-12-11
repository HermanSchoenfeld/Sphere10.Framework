// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RichTextText : RichTextBase {
	public override RichTextType Type => RichTextType.Text;

	[JsonProperty("text")]
	public Text Text { get; set; }
}

public class Text {
	[JsonProperty("content")]
	public string Content { get; set; }

	[JsonProperty("link")]
	public Link Link { get; set; }
}

public class Link {
	[JsonProperty("type")]
	public string Type => "url";

	[JsonProperty("url")]
	public string Url { get; set; }
}
