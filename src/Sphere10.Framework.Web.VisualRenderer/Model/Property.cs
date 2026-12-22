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
/// <summary>One property of a database.</summary>
public sealed record Property {

	/// <summary>Identifies the property to the views that name it.</summary>
	[XmlAttribute("key"), DefaultValue("")]
	public string Key { get; init; } = "";

	/// <summary>The property's name.</summary>
	[XmlAttribute("label"), DefaultValue("")]
	public string Label { get; init; } = "";

	/// <summary>The property's type, such as <c>title</c>, <c>select</c> or <c>date</c>.</summary>
	[XmlAttribute("type"), DefaultValue("text")]
	public string Type { get; init; } = "text";

	/// <summary>Whether the property is the record's title.</summary>
	[XmlAttribute("title"), DefaultValue(false)]
	public bool Title { get; init; }
}