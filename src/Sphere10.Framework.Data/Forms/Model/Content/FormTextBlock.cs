// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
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

namespace Sphere10.Framework.Data.Forms;

/// <summary>A block of text a form shows, such as a paragraph, a heading, a quote or an item of a list.</summary>
public abstract record FormTextBlock : FormContainer {

	/// <summary>The text: strings and inline elements such as <see cref="FormBold"/> and <see cref="FormLink"/>, in markup the element's own text.</summary>
	[JsonProperty("content", Order = 80, ItemConverterType = typeof(FormContentJsonConverter))]
	public object[] Content { get; init; } = [];

	/// <summary>The colour of the text.</summary>
	[XmlAttribute("color"), DefaultValue(FormColor.Default)]
	[JsonProperty("color", DefaultValueHandling = DefaultValueHandling.Ignore), JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormColor Color { get; init; }

	/// <summary>Whether <see cref="Content"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeContent() => Content is { Length: > 0 };
}
