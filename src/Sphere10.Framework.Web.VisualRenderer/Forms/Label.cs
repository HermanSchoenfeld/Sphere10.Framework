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
/// A line of text in a form as forms were written before blocks stood among their fields: <c>&lt;Label&gt;text&lt;/Label&gt;</c>.
/// Reading a form turns it into a <see cref="Paragraph"/>, so it is never written.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed record Label : Block {

	/// <summary>The text.</summary>
	[XmlText]
	[JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
	public string Text { get; init; }

	/// <summary>When the text was shown.</summary>
	[XmlIgnore]
	[JsonProperty("display", DefaultValueHandling = DefaultValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormDisplayPolicy Display { get; init; }

	/// <summary>The <c>display</c> attribute, which carries <see cref="Display"/> as text.</summary>
	[XmlAttribute("display")]
	public string DisplayText { get => FormEnumText.Write(Display); init => Display = FormEnumText.Read<FormDisplayPolicy>(value); }
}
