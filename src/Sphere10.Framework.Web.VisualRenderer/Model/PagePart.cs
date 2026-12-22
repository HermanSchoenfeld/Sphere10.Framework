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
/// A part of a website page: its <see cref="NavBar"/>, <see cref="Header"/>, <see cref="Footer"/> or one <see cref="Section"/>. A part is a
/// Notion page of its own, drawn by its themes' <c>page_content</c> template inside the page.
/// </summary>
public abstract record PagePart : Container, IPageContent {

	/// <summary>The part's title.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The part's name, which its anchor is made from.</summary>
	[XmlAttribute("name"), DefaultValue("")]
	public string Name { get; init; } = "";

	/// <summary>The part's description.</summary>
	[XmlAttribute("description"), DefaultValue("")]
	public string Description { get; init; } = "";

	/// <summary>The part's icon: an emoji or the address of a picture.</summary>
	[XmlAttribute("icon")]
	public string Icon { get; init; }

	/// <summary>The address of the part's cover, or null.</summary>
	[XmlAttribute("cover")]
	public string Cover { get; init; }

	/// <summary>The part of the cover kept in view: 0 its top, 1 its bottom. <see cref="double.NaN"/> leaves it to the theme.</summary>
	[XmlAttribute("coverPosition")]
	public double CoverPosition { get; init; } = double.NaN;

	/// <summary>The name of the separator the theme draws at the part's foot, such as <c>curve_up</c>, or null for none.</summary>
	[XmlAttribute("separator")]
	public string Separator { get; init; }

	/// <summary>The font the author gave the part.</summary>
	[XmlAttribute("font"), DefaultValue(PageFont.Default)]
	public PageFont Font { get; init; }

	/// <summary>How wide the author made the part.</summary>
	[XmlAttribute("width"), DefaultValue(PageWidth.Default)]
	public PageWidth Width { get; init; }

	/// <summary>Whether the author made the part's text small.</summary>
	[XmlAttribute("smallText"), DefaultValue(false)]
	public bool SmallText { get; init; }

	/// <summary>Whether the title is written on the cover.</summary>
	[XmlAttribute("titleOnCover"), DefaultValue(false)]
	public bool TitleOnCover { get; init; }

	/// <summary>Whether the part's theme is given its title, icon and cover to draw.</summary>
	[XmlAttribute("showTitle"), DefaultValue(true)]
	public bool ShowTitle { get; init; } = true;

	/// <summary>Whether the automatic references to the pages that this part holds are left out.</summary>
	[XmlAttribute("hideEmbeddedPages"), DefaultValue(false)]
	public bool HideEmbeddedPages { get; init; }

	/// <summary>When the part was created. <see cref="DateTimeOffset.MinValue"/> when unknown.</summary>
	[XmlAttribute("created")]
	public DateTimeOffset Created { get; init; }

	/// <summary>When the part was last changed. <see cref="DateTimeOffset.MinValue"/> when unknown.</summary>
	[XmlAttribute("updated")]
	public DateTimeOffset Updated { get; init; }

	/// <summary>The text under the title.</summary>
	[XmlElement("Subtitle")]
	public RichText Subtitle { get; init; } = new();

	public bool ShouldSerializeCoverPosition() => !double.IsNaN(CoverPosition);

	public bool ShouldSerializeCreated() => Created != DateTimeOffset.MinValue;

	public bool ShouldSerializeUpdated() => Updated != DateTimeOffset.MinValue;

	public bool ShouldSerializeSubtitle() => Subtitle is { IsEmpty: false };
}