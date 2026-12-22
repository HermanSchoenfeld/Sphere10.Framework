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
/// <summary>One tab of <see cref="Tabs"/>, holding the blocks it shows.</summary>
public sealed record Tab : Container {

	/// <summary>The tab's title.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The tab's icon: an emoji or the address of a picture.</summary>
	[XmlAttribute("icon")]
	public string Icon { get; init; }

	/// <summary>The tab's colour.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default)]
	public Color Color { get; init; }
}