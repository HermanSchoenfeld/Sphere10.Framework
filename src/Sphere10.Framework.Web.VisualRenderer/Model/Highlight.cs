// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Xml.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer;
/// <summary>Text in a colour, or on a coloured background.</summary>
public sealed record Highlight : InlineContainer {

	/// <summary>The colour of the text, or of its background for a colour whose name ends in <c>Background</c>.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default), JsonProperty("color", DefaultValueHandling = DefaultValueHandling.Ignore), JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public Color Color { get; init; }
}