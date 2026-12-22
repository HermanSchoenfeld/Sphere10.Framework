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
/// <summary>A property that a view shows.</summary>
public sealed record ViewColumn {

	/// <summary>The key of the property.</summary>
	[XmlAttribute("key"), DefaultValue("")]
	public string Key { get; init; } = "";

	/// <summary>The width of the column, in CSS pixels. 0 leaves it to the view.</summary>
	[XmlAttribute("width"), DefaultValue(0)]
	public int Width { get; init; }

	/// <summary>Whether the column wraps its text.</summary>
	[XmlAttribute("wrap"), DefaultValue(false)]
	public bool Wrap { get; init; }
}