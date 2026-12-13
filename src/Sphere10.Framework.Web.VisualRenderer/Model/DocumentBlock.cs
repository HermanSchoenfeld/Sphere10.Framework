// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A materialized page, or fragment when RenderFrame is false. ShowPageHeader=false renders children directly.</summary>
public sealed record DocumentBlock : VisualNode {
	public string Title { get; init; } = "";

	public string Name { get; init; } = "";

	public string Description { get; init; } = "";

	public VisualInline[] Subtitle { get; init; } = Array.Empty<VisualInline>();

	public string[] Keywords { get; init; } = Array.Empty<string>();

	public string Author { get; init; } = "";

	public DateTimeOffset? CreatedTime { get; init; }

	public DateTimeOffset? UpdatedTime { get; init; }

	public Icon Icon { get; init; }

	public string CoverUrl { get; init; }

	/// <summary>
	/// The part of the cover image to keep in view when the banner is less tall than the image: 0 keeps its top, 1 its bottom and 0.5
	/// its middle. Null leaves it to the theme.
	/// </summary>
	public double? CoverPosition { get; init; }

	public bool TitleOnCover { get; init; }

	/// <summary>
	/// Whether the author made the page as wide as the window (true) or left it the narrow column of a document (false). Null, when the
	/// source does not say, leaves the width to the theme. The <c>default</c> theme draws both, and a theme that keeps one width for every
	/// page sets its <c>page_full_width</c> token to <c>off</c>.
	/// </summary>
	public bool? FullWidth { get; init; }

	/// <summary>Whether the author made the text of the page small.</summary>
	public bool SmallText { get; init; }

	/// <summary>The font that the author gave the whole page.</summary>
	public PageFont Font { get; init; }

	public string PageStyle { get; init; } = "wide";

	public bool RenderFrame { get; init; } = true;

	public bool ShowPageHeader { get; init; } = true;

	/// <summary>Omit automatic references to contained pages from HTML within this document's scope.</summary>
	public bool HideEmbeddedPages { get; init; }

	public VisualNode[] Children { get; init; } = Array.Empty<VisualNode>();

	public string[] Themes { get; init; } = Array.Empty<string>();

	/// <summary>Trusted scalar presentation values, never source objects or service callbacks.</summary>
	public IReadOnlyDictionary<string, string> Tokens { get; init; } = new Dictionary<string, string>();

	public IReadOnlyDictionary<string, VisualNode> Slots { get; init; } = new Dictionary<string, VisualNode>();
}
