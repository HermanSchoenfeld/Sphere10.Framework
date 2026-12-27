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

namespace Sphere10.Framework.Data.Forms;

/// <summary>An inline element of a form's text, such as bold text or a link. In JSON each names its kind by its <c>type</c>.</summary>
[JsonObject(MemberSerialization.OptIn)]
[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]
[JsonSubType(typeof(FormBold), "bold")]
[JsonSubType(typeof(FormItalic), "italic")]
[JsonSubType(typeof(FormUnderline), "underline")]
[JsonSubType(typeof(FormStrikethrough), "strikethrough")]
[JsonSubType(typeof(FormCode), "code")]
[JsonSubType(typeof(FormHighlight), "highlight")]
[JsonSubType(typeof(FormLink), "link")]
[JsonSubType(typeof(FormBreak), "break")]
public abstract record FormInline {

	/// <summary>The element's text without its markup, which markup alone writes.</summary>
	[XmlAttribute("plainText")]
	public string PlainText { get; init; }
}
