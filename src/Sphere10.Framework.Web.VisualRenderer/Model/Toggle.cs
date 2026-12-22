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
/// <summary>A toggle: a summary that shows or hides the blocks it holds.</summary>
public sealed record Toggle : Container {

	/// <summary>The summary, which stays in view.</summary>
	[XmlElement("Summary")]
	public RichText Summary { get; init; } = new();

	/// <summary>The colour of the summary or of its background.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default)]
	public Color Color { get; init; }

	/// <summary>Whether it starts open.</summary>
	[XmlAttribute("open"), DefaultValue(false)]
	public bool Open { get; init; }
}