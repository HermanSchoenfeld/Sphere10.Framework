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

/// <summary>A list whose items are numbered, the element <c>&lt;NumberedList&gt;</c>.</summary>
[XmlRoot("NumberedList")]
public sealed record FormNumberedList : FormBlock {

	/// <summary>The number of the first item.</summary>
	[XmlAttribute("start"), DefaultValue(1), JsonProperty("start", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Start { get; init; } = 1;

	/// <summary>The colour of the list.</summary>
	[XmlAttribute("color"), DefaultValue(FormColor.Default), JsonProperty("color", DefaultValueHandling = DefaultValueHandling.Ignore), JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormColor Color { get; init; }

	/// <summary>The items.</summary>
	[XmlElement("ListItem"), JsonProperty("items")]
	public FormListItem[] Items { get; init; } = [];
}
