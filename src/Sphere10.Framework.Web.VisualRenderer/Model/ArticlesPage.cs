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
/// <summary>A listing of articles, beside the categories of its site.</summary>
public sealed record ArticlesPage : ListingPage {

	/// <summary>The category that stands for every article, drawn before the others.</summary>
	[XmlElement("Root")]
	public Category Root { get; init; }

	/// <summary>The categories, each with the categories beneath it.</summary>
	[XmlArray("Categories"), XmlArrayItem("Category")]
	public Category[] Categories { get; init; } = [];

	public bool ShouldSerializeCategories() => Categories is { Length: > 0 };
}