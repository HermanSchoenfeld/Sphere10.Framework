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
/// <summary>One group of a grouped view.</summary>
public sealed record ViewGroup {

	/// <summary>The group's name.</summary>
	[XmlAttribute("label"), DefaultValue("")]
	public string Label { get; init; } = "";

	/// <summary>The group's colour.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default)]
	public Color Color { get; init; }

	/// <summary>The keys of the records in the group, in order.</summary>
	[XmlAttribute("rows")]
	public string[] Rows { get; init; } = [];

	/// <summary>Whether the author hid the group.</summary>
	[XmlAttribute("hidden"), DefaultValue(false)]
	public bool Hidden { get; init; }

	public bool ShouldSerializeRows() => Rows is { Length: > 0 };
}