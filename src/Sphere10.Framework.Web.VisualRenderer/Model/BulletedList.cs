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
/// <summary>A bulleted list.</summary>
public sealed record BulletedList : Block {

	/// <summary>The colour of the list.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default), JsonProperty("color", DefaultValueHandling = DefaultValueHandling.Ignore), JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public Color Color { get; init; }

	/// <summary>The items, in order.</summary>
	[XmlElement("ListItem"), JsonProperty("items")]
	public ListItem[] Items { get; init; } = [];
}