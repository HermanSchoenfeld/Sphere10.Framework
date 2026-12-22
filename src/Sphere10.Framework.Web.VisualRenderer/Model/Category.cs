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
/// <summary>A category of articles, with the categories beneath it.</summary>
public sealed record Category {

	/// <summary>The category's title.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The address of the category's listing.</summary>
	[XmlAttribute("url"), DefaultValue("")]
	public string Url { get; init; } = "";

	/// <summary>The category's slug in its site.</summary>
	[XmlAttribute("slug"), DefaultValue("")]
	public string Slug { get; init; } = "";

	/// <summary>Whether the category is the one listed.</summary>
	[XmlAttribute("current"), DefaultValue(false)]
	public bool Current { get; init; }

	/// <summary>The categories beneath it.</summary>
	[XmlElement("Category")]
	public Category[] Children { get; init; } = [];
}