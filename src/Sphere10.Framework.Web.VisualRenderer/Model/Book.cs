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
/// <summary>An article of a library that holds articles of its own.</summary>
public sealed record Book : LibraryItem {

	/// <summary>Whether it is open, because the page that shows the navigation lies inside it.</summary>
	[XmlAttribute("open"), DefaultValue(false)]
	public bool Open { get; init; }

	/// <summary>The articles inside.</summary>
	[XmlElement("Book", typeof(Book)), XmlElement("Topic", typeof(Topic)), XmlElement("Entry", typeof(Entry))]
	public LibraryItem[] Items { get; init; } = [];
}