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
/// <summary>One series of a <see cref="Chart"/>.</summary>
public sealed record Series {

	/// <summary>The series' name.</summary>
	[XmlAttribute("label"), DefaultValue("")]
	public string Label { get; init; } = "";

	/// <summary>The series' colour.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default)]
	public Color Color { get; init; }

	/// <summary>One value per category. <see cref="double.NaN"/> where a category has none.</summary>
	[XmlAttribute("values")]
	public double[] Values { get; init; } = [];

	public bool ShouldSerializeValues() => Values is { Length: > 0 };
}