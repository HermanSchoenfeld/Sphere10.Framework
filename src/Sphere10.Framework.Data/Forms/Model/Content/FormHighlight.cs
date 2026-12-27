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

/// <summary>Coloured text, the element <c>&lt;Highlight&gt;</c>.</summary>
[XmlRoot("Highlight")]
public sealed record FormHighlight : FormInlineContainer {

	/// <summary>The colour.</summary>
	[XmlAttribute("color"), DefaultValue(FormColor.Default), JsonProperty("color", DefaultValueHandling = DefaultValueHandling.Ignore), JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormColor Color { get; init; }
}
