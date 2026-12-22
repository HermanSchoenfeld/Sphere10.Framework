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
/// <summary>The navigation of a library: its books, topics and entries.</summary>
public sealed record LibraryNavigation : Block {

	/// <summary>The library's key.</summary>
	[XmlAttribute("library"), DefaultValue("")]
	public string Library { get; init; } = "";

	/// <summary>The library's title.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The address of the library.</summary>
	[XmlAttribute("url"), DefaultValue("")]
	public string Url { get; init; } = "";

	/// <summary>Whether the page that shows the navigation is the library's own.</summary>
	[XmlAttribute("current"), DefaultValue(false)]
	public bool Current { get; init; }

	/// <summary>The books, topics and entries at the top of the library.</summary>
	[XmlElement("Book", typeof(Book)), XmlElement("Topic", typeof(Topic)), XmlElement("Entry", typeof(Entry))]
	public LibraryItem[] Items { get; init; } = [];
}