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
/// <summary>What the author gave one column of a <see cref="Table"/>.</summary>
public sealed record TableColumn {

	/// <summary>The width, in CSS pixels. 0 leaves it to the table.</summary>
	[XmlAttribute("width"), DefaultValue(0)]
	public int Width { get; init; }

	/// <summary>The colour of the column.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default)]
	public Color Color { get; init; }
}