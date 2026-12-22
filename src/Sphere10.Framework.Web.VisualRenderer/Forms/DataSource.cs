// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Xml.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Sphere10.Framework.Application;

/// <summary>
/// The declaration of where the rows of a named option list come from. A choice field or a repeater names it, and the provider it
/// names fetches the rows. A source that a field names without declaring it is a host source of that name.
/// </summary>
[JsonObject(MemberSerialization.OptIn)]
public class FormDataSource {

	/// <summary>The provider of a source whose options are written in its declaration.</summary>
	public const string ListProvider = "list";

	/// <summary>The provider of a source the host registered under the source's name, which is the default.</summary>
	public const string HostProvider = "host";

	/// <summary>The provider of a source that is an address returning a JSON array.</summary>
	public const string UrlProvider = "url";

	/// <summary>The name fields refer to the source by.</summary>
	[XmlAttribute("name")]
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string Name { get; set; }

	/// <summary>The name of the provider that fetches the rows. Null is the list provider when options are written, and the host provider otherwise.</summary>
	[XmlAttribute("provider")]
	[JsonProperty("provider", NullValueHandling = NullValueHandling.Ignore)]
	public string Provider { get; set; }

	/// <summary>What the provider fetches, such as an address. It may name fields as <c>{FieldID}</c> tokens, which makes the list depend on them.</summary>
	[XmlAttribute("source")]
	[JsonProperty("source", NullValueHandling = NullValueHandling.Ignore)]
	public string Source { get; set; }

	/// <summary>The member of a fetched row that holds an option's value, for a provider that reads rows of any shape.</summary>
	[XmlAttribute("valueField")]
	[JsonProperty("valueField", NullValueHandling = NullValueHandling.Ignore)]
	public string ValueField { get; set; }

	/// <summary>The member of a fetched row that holds an option's text, for a provider that reads rows of any shape.</summary>
	[XmlAttribute("textField")]
	[JsonProperty("textField", NullValueHandling = NullValueHandling.Ignore)]
	public string TextField { get; set; }

	/// <summary>When the rows are fetched.</summary>
	[XmlIgnore]
	[JsonProperty("resolve", DefaultValueHandling = DefaultValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormDataSourceResolve Resolve { get; set; }

	/// <summary>The <c>resolve</c> attribute of the XML syntax, which carries <see cref="Resolve"/> as text.</summary>
	[XmlAttribute("resolve")]
	public string ResolveText {
		get => FormEnumText.Write(Resolve);
		set => Resolve = FormEnumText.Read<FormDataSourceResolve>(value);
	}

	/// <summary>The options written in the declaration, which the list provider returns.</summary>
	[XmlElement("Option")]
	[JsonProperty("options")]
	public FormOption[] Options { get; set => field = value ?? Array.Empty<FormOption>(); } = Array.Empty<FormOption>();

	/// <summary>The provider that fetches the rows, which is <see cref="Provider"/> or the default for what the declaration holds.</summary>
	[XmlIgnore]
	public string EffectiveProvider => !string.IsNullOrWhiteSpace(Provider) ? Provider : Options.Length > 0 ? ListProvider : HostProvider;

	/// <summary>Whether <see cref="Options"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeOptions() => Options.Length > 0;
}
