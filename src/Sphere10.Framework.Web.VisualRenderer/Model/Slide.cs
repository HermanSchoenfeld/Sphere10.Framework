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

/// <summary>One slide of a <see cref="Carousel"/>: a picture that fills it, with the blocks it shows over the picture.</summary>
public sealed record Slide : Container {

	/// <summary>The slide's title, which names it to its author and is not shown.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The address of the picture that fills the slide, or null for none.</summary>
	[XmlAttribute("background")]
	public string Background { get; init; }

	/// <summary>The slide's colour.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default)]
	public Color Color { get; init; }
}
