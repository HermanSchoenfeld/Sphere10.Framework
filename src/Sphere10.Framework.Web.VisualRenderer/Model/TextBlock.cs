// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Xml.Serialization;

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// A block of text that may hold blocks after its text, as Notion's paragraphs, headings, quotes, callouts, to-dos and list items do. In the
/// markup its text comes first and its blocks follow: <c>&lt;Callout&gt;Drafts stay &lt;Bold&gt;here&lt;/Bold&gt;.&lt;Paragraph&gt;…&lt;/Paragraph&gt;&lt;/Callout&gt;</c>.
/// </summary>
public abstract record TextBlock : Container {

	/// <summary>The text: strings and <see cref="Inline"/> elements, in order.</summary>
	[JsonProperty("content", Order = 80, ItemConverterType = typeof(VisualContentJsonConverter))]
	public object[] Content { get; init; } = [];

	/// <summary>The colour of the text or of its background.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default)]
	[JsonProperty("color", DefaultValueHandling = DefaultValueHandling.Ignore), JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public Color Color { get; init; }

	/// <summary>Whether <see cref="Content"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeContent() => Content is { Length: > 0 };
}
