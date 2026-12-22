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

namespace Sphere10.Framework.Web.VisualRenderer;
/// <summary>A block that a theme's template of that name draws, with tokens and slots of blocks. It is for programmers, for what a theme wants beyond the model.</summary>
public sealed record Template : Block {

	/// <summary>The name of the template.</summary>
	[XmlAttribute("name"), DefaultValue("")]
	public string Name { get; init; } = "";

	/// <summary>The themes that draw the template and its slots. Empty keeps the themes in force.</summary>
	[XmlAttribute("themes")]
	public string[] Themes { get; init; } = [];

	/// <summary>Trusted values that the template inserts as they are.</summary>
	[XmlArray("Tokens"), XmlArrayItem("Token")]
	public Token[] Tokens { get; init; } = [];

	/// <summary>The slots: blocks drawn into the template under the slot's name.</summary>
	[XmlElement("Slot")]
	public Slot[] Slots { get; init; } = [];

	public bool ShouldSerializeThemes() => Themes is { Length: > 0 };

	public bool ShouldSerializeTokens() => Tokens is { Length: > 0 };
}