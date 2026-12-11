// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(RichTextText), RichTextType.TextValue)]
[JsonSubType(typeof(RichTextEquation), RichTextType.EquationValue)]
[JsonSubType(typeof(RichTextMention), RichTextType.MentionValue)]
[JsonFallbackSubType(typeof(RichTextBase))]
public class RichTextBase {
	[JsonProperty("plain_text")]
	public string PlainText { get; set; }

	[JsonProperty("href")]
	public string Href { get; set; }

	[JsonProperty("annotations")]
	public Annotations Annotations { get; set; }

	[JsonProperty("type")]
	public virtual RichTextType Type { get; set; }
}

public class Annotations {
	[JsonProperty("bold")]
	public bool IsBold { get; set; }

	[JsonProperty("italic")]
	public bool IsItalic { get; set; }

	[JsonProperty("strikethrough")]
	public bool IsStrikeThrough { get; set; }

	[JsonProperty("underline")]
	public bool IsUnderline { get; set; }

	[JsonProperty("code")]
	public bool IsCode { get; set; }

	[JsonProperty("color")]
	public Color? Color { get; set; }
}
