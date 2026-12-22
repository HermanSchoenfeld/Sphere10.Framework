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
/// <summary>One page: the blocks of a Notion page, under its title, icon and cover. A website's page is the same page with a navigation bar, header and footer.</summary>
public sealed record Page : PageBase, IPageContent {

	/// <summary>The font the author gave the whole page.</summary>
	[XmlAttribute("font"), DefaultValue(PageFont.Default)]
	public PageFont Font { get; init; }

	/// <summary>
	/// How wide the author made the page. The <c>default</c> theme draws both widths, and a theme that keeps one width for every page sets its
	/// <c>page_full_width</c> token to <c>off</c>.
	/// </summary>
	[XmlAttribute("width"), DefaultValue(PageWidth.Default)]
	public PageWidth Width { get; init; }

	/// <summary>Whether the author made the page's text small.</summary>
	[XmlAttribute("smallText"), DefaultValue(false)]
	public bool SmallText { get; init; }

	/// <summary>Whether the title is written on the cover.</summary>
	[XmlAttribute("titleOnCover"), DefaultValue(false)]
	public bool TitleOnCover { get; init; }

	/// <summary>Whether the title, icon and cover are drawn above the blocks.</summary>
	[XmlAttribute("showTitle"), DefaultValue(true)]
	public bool ShowTitle { get; init; } = true;

	/// <summary>Whether the automatic references to the pages that this page holds are left out.</summary>
	[XmlAttribute("hideEmbeddedPages"), DefaultValue(false)]
	public bool HideEmbeddedPages { get; init; }

	/// <summary>The text under the title, such as a database's description.</summary>
	[XmlElement("Subtitle")]
	public RichText Subtitle { get; init; } = new();

	/// <summary>The blocks, in order. Their elements are the block vocabulary of <see cref="VisualMarkup"/>.</summary>
	public Block[] Children { get; init; } = [];

	public bool ShouldSerializeSubtitle() => Subtitle is { IsEmpty: false };
}