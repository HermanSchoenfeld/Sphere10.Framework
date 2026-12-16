// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>
/// What the drop-down, the radio list and the check list share. The choices are the options written in the field followed by the
/// rows of its data source, which the binder adds. A value has to be one of them whenever the field has any.
/// </summary>
public abstract class FormChoiceField : FormField {

	/// <summary>The name of the data source that supplies further options, or null for none.</summary>
	[XmlAttribute("datasource")]
	[JsonProperty("dataSource", NullValueHandling = NullValueHandling.Ignore)]
	public string DataSource { get; set; }

	/// <summary>The choices. In a definition they are the ones written in the field, and in a bound form the data source's rows follow them.</summary>
	[XmlElement("Option")]
	[JsonProperty("options", Order = 91)]
	public FormOption[] Options { get; set => field = value ?? Array.Empty<FormOption>(); } = Array.Empty<FormOption>();

	/// <summary>Whether <see cref="Options"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeOptions() => Options.Length > 0;

	/// <inheritdoc />
	public override bool IsWellFormed(string value) => Options.Length == 0 || Options.Any(option => option.Value == value);

	/// <inheritdoc />
	public override string GetInvalidMessage(FormMessages messages) => messages.InvalidOption;
}
