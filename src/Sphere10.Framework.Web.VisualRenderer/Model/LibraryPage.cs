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
/// A page of a library: the listing of the library or of one of its topics, or one of its articles, beside the library's navigation. An
/// article is a whole Notion page, with its own title, cover and themes, so it is the page's <see cref="Article"/>.
/// </summary>
public sealed record LibraryPage : ListingPage {

	/// <summary>The library's key.</summary>
	[XmlAttribute("library"), DefaultValue("")]
	public string Library { get; init; } = "";

	/// <summary>The library's title.</summary>
	[XmlAttribute("libraryTitle"), DefaultValue("")]
	public string LibraryTitle { get; init; } = "";

	/// <summary>The address of the library.</summary>
	[XmlAttribute("libraryUrl"), DefaultValue("")]
	public string LibraryUrl { get; init; } = "";

	/// <summary>The slug of this page in the library.</summary>
	[XmlAttribute("current"), DefaultValue("")]
	public string Current { get; init; } = "";

	/// <summary>The heading of a topic's listing. Empty for the library's own listing and for an article.</summary>
	[XmlAttribute("heading"), DefaultValue("")]
	public string Heading { get; init; } = "";

	/// <summary>The line under a listing's heading, such as how many articles it holds.</summary>
	[XmlAttribute("lead"), DefaultValue("")]
	public string Lead { get; init; } = "";

	/// <summary>The address of the file that holds the library's whole navigation, or null.</summary>
	[XmlAttribute("indexUrl")]
	public string IndexUrl { get; init; }

	/// <summary>The way from the library down to a topic.</summary>
	[XmlElement("Breadcrumb")]
	public Breadcrumb Breadcrumb { get; init; }

	/// <summary>The library's navigation, as far as this page shows it.</summary>
	[XmlElement("Navigation")]
	public LibraryNavigation Navigation { get; init; }

	/// <summary>The article, when the page is one.</summary>
	[XmlElement("Article")]
	public Page Article { get; init; }

	/// <summary>Whether the page is the library's own listing.</summary>
	[XmlIgnore]
	public bool IsLibraryRoot => Article is null && string.IsNullOrEmpty(Heading);
}