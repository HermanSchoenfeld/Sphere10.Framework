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
/// <summary>A link shown as a card, with the title, description and pictures of the page it leads to.</summary>
public sealed record Bookmark : Block {

	/// <summary>The address.</summary>
	[XmlAttribute("url"), DefaultValue("")]
	public string Url { get; init; } = "";

	/// <summary>The title of the page.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The description of the page.</summary>
	[XmlAttribute("description"), DefaultValue("")]
	public string Description { get; init; } = "";

	/// <summary>The address of the page's preview picture.</summary>
	[XmlAttribute("image"), DefaultValue("")]
	public string Image { get; init; } = "";

	/// <summary>The address of the site's icon.</summary>
	[XmlAttribute("icon"), DefaultValue("")]
	public string Icon { get; init; } = "";

	/// <summary>The caption.</summary>
	[XmlElement("Caption")]
	public RichText Caption { get; init; } = new();

	public bool ShouldSerializeCaption() => Caption is { IsEmpty: false };
}