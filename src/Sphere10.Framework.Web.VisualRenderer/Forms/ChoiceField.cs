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

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>A field whose value is chosen from options, written in it or read from a data source when the form is bound.</summary>
public abstract record ChoiceField : Field {

	/// <summary>The name of the data source whose rows become options after those written in the field.</summary>
	[XmlAttribute("dataSource")]
	[JsonProperty("dataSource", NullValueHandling = NullValueHandling.Ignore)]
	public string DataSource { get; init; }

	/// <summary>The options written in the field.</summary>
	[XmlElement("Option")]
	[JsonProperty("options", Order = 91)]
	public Option[] Options { get; init; } = [];

	/// <summary>The data source written in lower case, as choice fields were written before.</summary>
	[XmlAttribute("datasource"), EditorBrowsable(EditorBrowsableState.Never)]
	public string DataSourceAttribute { get => null; init => DataSource = value; }

	/// <summary>Whether <see cref="Options"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeOptions() => Options is { Length: > 0 };
}
