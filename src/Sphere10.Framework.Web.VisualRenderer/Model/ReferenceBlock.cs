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
/// <summary>A line that refers to a page or a database. A mention inside text is a <see cref="Reference"/>.</summary>
public sealed record ReferenceBlock : Block {

	/// <summary>The address of the page. Null when it cannot be linked.</summary>
	[XmlAttribute("url")]
	public string Url { get; init; }

	/// <summary>The title shown.</summary>
	[XmlAttribute("label"), DefaultValue("")]
	public string Label { get; init; } = "";

	/// <summary>The page's icon: an emoji or the address of a picture.</summary>
	[XmlAttribute("icon")]
	public string Icon { get; init; }

	/// <summary>Whether the icon is shown as the mark of a link to a page.</summary>
	[XmlAttribute("indicator"), DefaultValue(false)]
	public bool Indicator { get; init; }

	/// <summary>Whether the page can be reached. An unavailable page is shown without a link.</summary>
	[XmlAttribute("available"), DefaultValue(true)]
	public bool Available { get; init; } = true;

	/// <summary>Whether the page is one that its parent holds, as a Notion child page is, rather than one it links to.</summary>
	[XmlAttribute("embedded"), DefaultValue(false)]
	public bool Embedded { get; init; }
}