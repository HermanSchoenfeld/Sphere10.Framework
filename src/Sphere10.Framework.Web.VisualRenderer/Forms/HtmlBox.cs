// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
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

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// A link in a form as forms were written before links were inline: <c>&lt;HtmlBox text="the FAQ" url="https://…" /&gt;</c>.
/// Reading a form turns it into a <see cref="Paragraph"/> holding a <see cref="Link"/>, so it is never written.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed record HtmlBox : Block {

	/// <summary>The text of the link.</summary>
	[XmlAttribute("text")]
	[JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
	public string Text { get; init; }

	/// <summary>Where the link goes, or null for text alone.</summary>
	[XmlAttribute("url")]
	[JsonProperty("url", NullValueHandling = NullValueHandling.Ignore)]
	public string Url { get; init; }

	/// <summary>When the link was shown.</summary>
	[XmlIgnore]
	[JsonProperty("display", DefaultValueHandling = DefaultValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormDisplayPolicy Display { get; init; }

	/// <summary>The <c>display</c> attribute, which carries <see cref="Display"/> as text.</summary>
	[XmlAttribute("display")]
	public string DisplayText { get => FormEnumText.Write(Display); init => Display = FormEnumText.Read<FormDisplayPolicy>(value); }
}
