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
/// <summary>A place in a library's navigation: a <see cref="Book"/>, a <see cref="Topic"/> or an <see cref="Entry"/>.</summary>
public abstract record LibraryItem {

	/// <summary>The title.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The address.</summary>
	[XmlAttribute("url"), DefaultValue("")]
	public string Url { get; init; } = "";

	/// <summary>The slug in its site.</summary>
	[XmlAttribute("slug"), DefaultValue("")]
	public string Slug { get; init; } = "";

	/// <summary>Whether it is the page that shows the navigation.</summary>
	[XmlAttribute("current"), DefaultValue(false)]
	public bool Current { get; init; }
}