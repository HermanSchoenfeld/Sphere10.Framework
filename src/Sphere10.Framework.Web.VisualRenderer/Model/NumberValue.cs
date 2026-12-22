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
/// <summary>A number, with the text that shows it in its format.</summary>
public sealed record NumberValue : VisualValue {

	/// <summary>The number. <see cref="double.NaN"/> when there is none.</summary>
	[XmlAttribute("number")]
	public double Number { get; init; } = double.NaN;

	/// <summary>The number as its format shows it, or null to show it plainly.</summary>
	[XmlAttribute("text")]
	public string Text { get; init; }

	/// <summary>Whether there is a number.</summary>
	[XmlIgnore]
	public bool HasNumber => !double.IsNaN(Number);

	public bool ShouldSerializeNumber() => HasNumber;
}