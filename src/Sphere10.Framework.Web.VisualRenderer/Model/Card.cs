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
/// <summary>One card of a <see cref="GalleryPage"/>, which links to its page. Its text is the summary.</summary>
public sealed record Card {

	/// <summary>The card's title.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The address of the card's page.</summary>
	[XmlAttribute("url"), DefaultValue("")]
	public string Url { get; init; } = "";

	/// <summary>The address of the card's cover, or null.</summary>
	[XmlAttribute("cover")]
	public string Cover { get; init; }

	/// <summary>The part of the cover kept in view: 0 its top, 1 its bottom. <see cref="double.NaN"/> leaves it to the theme.</summary>
	[XmlAttribute("coverPosition")]
	public double CoverPosition { get; init; } = double.NaN;

	/// <summary>The names of the badges the card is filtered by.</summary>
	[XmlAttribute("badges")]
	public string[] Badges { get; init; } = [];

	/// <summary>The summary.</summary>
	[XmlText]
	public string Summary { get; init; } = "";

	public bool ShouldSerializeCoverPosition() => !double.IsNaN(CoverPosition);

	public bool ShouldSerializeBadges() => Badges is { Length: > 0 };
}