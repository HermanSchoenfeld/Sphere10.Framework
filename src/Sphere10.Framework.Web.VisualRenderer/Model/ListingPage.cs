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
/// <summary>A page that lists articles a page at a time: an <see cref="ArticlesPage"/> or the listing of a <see cref="LibraryPage"/>.</summary>
public abstract record ListingPage : PageBase {

	/// <summary>The summaries of the articles this page of the listing shows.</summary>
	[XmlElement("ArticleSummary")]
	public ArticleSummary[] Articles { get; init; } = [];

	/// <summary>Which page of the listing this is, from 1.</summary>
	[XmlAttribute("pageNumber"), DefaultValue(1)]
	public int PageNumber { get; init; } = 1;

	/// <summary>How many pages the listing has.</summary>
	[XmlAttribute("pageCount"), DefaultValue(1)]
	public int PageCount { get; init; } = 1;

	/// <summary>How many articles a page of the listing shows.</summary>
	[XmlAttribute("pageSize"), DefaultValue(0)]
	public int PageSize { get; init; }

	/// <summary>How many articles the listing has.</summary>
	[XmlAttribute("totalCount"), DefaultValue(0)]
	public int TotalCount { get; init; }

	/// <summary>The address of each page of the listing, in order. The theme draws the links between them.</summary>
	[XmlArray("PageUrls"), XmlArrayItem("Url")]
	public string[] PageUrls { get; init; } = [];

	/// <summary>The themes that draw the summaries and their page links. Empty keeps the page's themes.</summary>
	[XmlAttribute("listingThemes")]
	public string[] ListingThemes { get; init; } = [];

	public bool ShouldSerializePageUrls() => PageUrls is { Length: > 0 };

	public bool ShouldSerializeListingThemes() => ListingThemes is { Length: > 0 };
}