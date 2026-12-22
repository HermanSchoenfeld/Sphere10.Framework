// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// A named source of rows that choice fields take their options from and repeaters repeat over. Its provider reads the rows: options
/// written in it (<see cref="ListProvider"/>), a source the host registered (<see cref="HostProvider"/>) or a web address
/// (<see cref="UrlProvider"/>).
/// </summary>
[JsonObject(MemberSerialization.OptIn)]
public sealed record DataSource {

	/// <summary>The provider of a source whose rows are written in it.</summary>
	public const string ListProvider = "list";

	/// <summary>The provider of a source the host registered under the source's name.</summary>
	public const string HostProvider = "host";

	/// <summary>The provider of a source read from a web address.</summary>
	public const string UrlProvider = "url";

	/// <summary>The name that choice fields and repeaters use.</summary>
	[XmlAttribute("name")]
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string Name { get; init; }

	/// <summary>The name of the provider, or null for the provider that <see cref="EffectiveProvider"/> picks.</summary>
	[XmlAttribute("provider")]
	[JsonProperty("provider", NullValueHandling = NullValueHandling.Ignore)]
	public string Provider { get; init; }

	/// <summary>Where the provider reads the rows, such as a web address, with <c>{Field}</c> tokens for the values of fields.</summary>
	[XmlAttribute("source")]
	[JsonProperty("source", NullValueHandling = NullValueHandling.Ignore)]
	public string Source { get; init; }

	/// <summary>The member of a row read from a web address that holds its value, or null for <c>value</c>.</summary>
	[XmlAttribute("valueField")]
	[JsonProperty("valueField", NullValueHandling = NullValueHandling.Ignore)]
	public string ValueField { get; init; }

	/// <summary>The member of a row read from a web address that holds its text, or null for <c>text</c>.</summary>
	[XmlAttribute("textField")]
	[JsonProperty("textField", NullValueHandling = NullValueHandling.Ignore)]
	public string TextField { get; init; }

	/// <summary>When the rows are read: as the form is drawn, or by the page once it has loaded.</summary>
	[XmlIgnore]
	[JsonProperty("resolve", DefaultValueHandling = DefaultValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormDataSourceResolve Resolve { get; init; }

	/// <summary>The <c>resolve</c> attribute, which carries <see cref="Resolve"/> as text.</summary>
	[XmlAttribute("resolve")]
	public string ResolveText {
		get => FormEnumText.Write(Resolve);
		init => Resolve = FormEnumText.Read<FormDataSourceResolve>(value);
	}

	/// <summary>The rows of a list source.</summary>
	[XmlElement("Option")]
	[JsonProperty("options")]
	public Option[] Options { get; init; } = [];

	/// <summary>The provider that reads the rows: the one named, else a list when options are written, else the host's.</summary>
	[XmlIgnore]
	public string EffectiveProvider => !string.IsNullOrWhiteSpace(Provider) ? Provider : Options is { Length: > 0 } ? ListProvider : HostProvider;

	/// <summary>Whether <see cref="Options"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeOptions() => Options is { Length: > 0 };
}
