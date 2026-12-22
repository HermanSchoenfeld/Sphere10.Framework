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
/// <summary>
/// What every page has: its details, its themes and tokens, and the framing of a website around it, which is an optional navigation bar,
/// header and footer. The page classes are the kinds of page a website has: <see cref="Page"/>, <see cref="SectionedPage"/>,
/// <see cref="ArticlesPage"/>, <see cref="LibraryPage"/> and <see cref="GalleryPage"/>.
/// </summary>
public abstract record PageBase : Node {

	/// <summary>The page's title.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The page's name, which its anchor in a site is made from.</summary>
	[XmlAttribute("name"), DefaultValue("")]
	public string Name { get; init; } = "";

	/// <summary>The page's description, for search engines and previews.</summary>
	[XmlAttribute("description"), DefaultValue("")]
	public string Description { get; init; } = "";

	/// <summary>The page's author.</summary>
	[XmlAttribute("author"), DefaultValue("")]
	public string Author { get; init; } = "";

	/// <summary>The page's icon: an emoji or the address of a picture.</summary>
	[XmlAttribute("icon")]
	public string Icon { get; init; }

	/// <summary>The address of the page's cover, or null.</summary>
	[XmlAttribute("cover")]
	public string Cover { get; init; }

	/// <summary>The part of the cover kept in view when the banner is less tall than the picture: 0 its top, 1 its bottom. <see cref="double.NaN"/> leaves it to the theme.</summary>
	[XmlAttribute("coverPosition")]
	public double CoverPosition { get; init; } = double.NaN;

	/// <summary>When the page was created. <see cref="DateTimeOffset.MinValue"/> when unknown.</summary>
	[XmlAttribute("created")]
	public DateTimeOffset Created { get; init; }

	/// <summary>When the page was last changed. <see cref="DateTimeOffset.MinValue"/> when unknown.</summary>
	[XmlAttribute("updated")]
	public DateTimeOffset Updated { get; init; }

	/// <summary>The style the theme's page template is given.</summary>
	[XmlAttribute("style"), DefaultValue("wide")]
	public string Style { get; init; } = "wide";

	/// <summary>Whether the page is drawn inside its theme's whole document. A page drawn as a fragment of another is not.</summary>
	[XmlAttribute("frame"), DefaultValue(true)]
	public bool Frame { get; init; } = true;

	/// <summary>The themes that draw the page, in their order. Empty keeps the themes the renderer was given.</summary>
	[XmlAttribute("themes")]
	public string[] Themes { get; init; } = [];

	/// <summary>The page's keywords, for search engines.</summary>
	[XmlArray("Keywords"), XmlArrayItem("Keyword")]
	public string[] Keywords { get; init; } = [];

	/// <summary>Trusted values that the themes' templates insert as they are.</summary>
	[XmlArray("Tokens"), XmlArrayItem("Token")]
	public Token[] Tokens { get; init; } = [];

	/// <summary>The site's navigation bar above the page, or null.</summary>
	[XmlElement("NavBar")]
	public NavBar NavBar { get; init; }

	/// <summary>The site's header above the page, or null.</summary>
	[XmlElement("Header")]
	public Header Header { get; init; }

	/// <summary>The site's footer below the page, or null.</summary>
	[XmlElement("Footer")]
	public Footer Footer { get; init; }

	/// <summary>Whether the page's cover has a position.</summary>
	[XmlIgnore]
	public bool HasCoverPosition => !double.IsNaN(CoverPosition);

	public bool ShouldSerializeCoverPosition() => HasCoverPosition;

	public bool ShouldSerializeCreated() => Created != DateTimeOffset.MinValue;

	public bool ShouldSerializeUpdated() => Updated != DateTimeOffset.MinValue;

	public bool ShouldSerializeThemes() => Themes is { Length: > 0 };

	public bool ShouldSerializeKeywords() => Keywords is { Length: > 0 };

	public bool ShouldSerializeTokens() => Tokens is { Length: > 0 };
}