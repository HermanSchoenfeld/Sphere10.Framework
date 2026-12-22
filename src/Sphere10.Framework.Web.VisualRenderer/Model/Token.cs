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
/// <summary>A named value that a theme's template inserts. Its text is the value.</summary>
public sealed record Token {

	/// <summary>The name.</summary>
	[XmlAttribute("name"), DefaultValue("")]
	public string Name { get; init; } = "";

	/// <summary>The value.</summary>
	[XmlText]
	public string Value { get; init; } = "";
}