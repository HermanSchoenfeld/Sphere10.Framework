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
/// A section of a form, with a heading and the fields and blocks it holds, which may include sections of their own. Its blocks are its
/// content: <c>&lt;Section title="About you"&gt;&lt;TextBox id="Name" /&gt;&lt;/Section&gt;</c>.
/// </summary>
/// <remarks>Its XML type name is <c>FormSection</c>, so that it never meets the page's <see cref="VisualRenderer.Section"/> in a serializer.</remarks>
[XmlType("FormSection")]
public sealed record Section : Container {

	/// <summary>The heading of the section.</summary>
	[XmlAttribute("title")]
	[JsonProperty("title", Order = -18, NullValueHandling = NullValueHandling.Ignore)]
	public string Title { get; init; }

	/// <summary>Text under the heading, whose <c>{ID}</c> tokens name a field, whose value they show, or a section, whose description they show.</summary>
	[XmlAttribute("description")]
	[JsonProperty("description", Order = -17, NullValueHandling = NullValueHandling.Ignore)]
	public string Description { get; init; }

	/// <summary>When the section is shown.</summary>
	[XmlIgnore]
	[JsonProperty("display", Order = -19, DefaultValueHandling = DefaultValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormDisplayPolicy Display { get; init; }

	/// <summary>The <c>display</c> attribute, which carries <see cref="Display"/> as text.</summary>
	[XmlAttribute("display")]
	public string DisplayText { get => FormEnumText.Write(Display); init => Display = FormEnumText.Read<FormDisplayPolicy>(value); }

	/// <summary>The blocks written inside a <c>&lt;Fields&gt;</c> element, as sections were written before their blocks became their content.</summary>
	[XmlArray("Fields"), EditorBrowsable(EditorBrowsableState.Never)]
	public Block[] FieldsElement { get => null; init => WrappedChildren = [.. WrappedChildren ?? [], .. value ?? []]; }
}
