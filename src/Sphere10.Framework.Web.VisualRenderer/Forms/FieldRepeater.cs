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
/// A template of fields and blocks that is repeated once for each row of a data source when the form is bound. The template's
/// identifiers, labels and titles take the row's tokens: <c>{@}</c> for its index, <c>{Value}</c>, <c>{Text}</c> and its columns.
/// </summary>
public sealed record FieldRepeater : Container {

	/// <summary>The name of the data source whose rows the template is repeated for.</summary>
	[XmlAttribute("dataSource")]
	[JsonProperty("dataSource", NullValueHandling = NullValueHandling.Ignore)]
	public string DataSource { get; init; }

	/// <summary>When the repeated blocks are shown.</summary>
	[XmlIgnore]
	[JsonProperty("display", Order = -19, DefaultValueHandling = DefaultValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormDisplayPolicy Display { get; init; }

	/// <summary>The <c>display</c> attribute, which carries <see cref="Display"/> as text.</summary>
	[XmlAttribute("display")]
	public string DisplayText { get => FormEnumText.Write(Display); init => Display = FormEnumText.Read<FormDisplayPolicy>(value); }

	/// <summary>The data source written in lower case, as repeaters were written before.</summary>
	[XmlAttribute("datasource"), EditorBrowsable(EditorBrowsableState.Never)]
	public string DataSourceAttribute { get => null; init => DataSource = value; }

	/// <summary>The blocks written inside a <c>&lt;Fields&gt;</c> element, as repeaters were written before their blocks became their content.</summary>
	[XmlArray("Fields"), EditorBrowsable(EditorBrowsableState.Never)]
	public Block[] FieldsElement { get => null; init => WrappedChildren = [.. WrappedChildren ?? [], .. value ?? []]; }
}
