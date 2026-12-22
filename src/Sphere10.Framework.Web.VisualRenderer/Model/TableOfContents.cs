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
/// <summary>A table of contents. With no entries, the headings of its page fill it.</summary>
public sealed record TableOfContents : Block {

	/// <summary>The colour of the table.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default)]
	public Color Color { get; init; }

	/// <summary>The entries, in order.</summary>
	[XmlElement("TableOfContentsEntry")]
	public TableOfContentsEntry[] Entries { get; init; } = [];
}