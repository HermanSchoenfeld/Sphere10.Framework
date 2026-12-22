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
/// <summary>The summary of one article in a listing, which links to the article. Its text is the summary.</summary>
public sealed record ArticleSummary {

	/// <summary>The article's title.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The article's address.</summary>
	[XmlAttribute("url"), DefaultValue("")]
	public string Url { get; init; } = "";

	/// <summary>The article's slug in its site.</summary>
	[XmlAttribute("slug"), DefaultValue("")]
	public string Slug { get; init; } = "";

	/// <summary>When the article was created.</summary>
	[XmlAttribute("created")]
	public DateTimeOffset Created { get; init; }

	/// <summary>The article's icon: an emoji or the address of a picture.</summary>
	[XmlAttribute("icon")]
	public string Icon { get; init; }

	/// <summary>The address of the article's feature picture, or null.</summary>
	[XmlAttribute("image")]
	public string Image { get; init; }

	/// <summary>Whether the summary takes the listing's alternate look, as every second one does.</summary>
	[XmlAttribute("alternate"), DefaultValue(false)]
	public bool Alternate { get; init; }

	/// <summary>The themes that draw the summary's feature. Empty keeps the listing's.</summary>
	[XmlAttribute("themes")]
	public string[] Themes { get; init; } = [];

	/// <summary>The summary.</summary>
	[XmlText]
	public string Summary { get; init; } = "";

	public bool ShouldSerializeThemes() => Themes is { Length: > 0 };
}