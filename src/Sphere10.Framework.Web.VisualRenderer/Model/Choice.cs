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
/// <summary>One option of a select, a multi-select or a status. Its text is the option's label.</summary>
public sealed record Choice {

	/// <summary>The label.</summary>
	[XmlText]
	public string Label { get; init; } = "";

	/// <summary>The option's colour.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default)]
	public Color Color { get; init; }
}