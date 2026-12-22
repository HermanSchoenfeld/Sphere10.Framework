// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;

using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>An element inside text, such as a style, a link, a mention or an equation. Text itself is a plain string beside them.</summary>
[JsonObject(MemberSerialization.OptIn)]
[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]
[JsonSubType(typeof(Bold), "bold")]
[JsonSubType(typeof(Italic), "italic")]
[JsonSubType(typeof(Underline), "underline")]
[JsonSubType(typeof(Strikethrough), "strikethrough")]
[JsonSubType(typeof(Code), "code")]
[JsonSubType(typeof(Highlight), "highlight")]
[JsonSubType(typeof(Link), "link")]
[JsonSubType(typeof(Break), "break")]
public abstract record Inline {

	/// <summary>What the text renderer writes in the element's place. Null lets it write the element's text.</summary>
	[XmlAttribute("plainText")]
	public string PlainText { get; init; }
}
