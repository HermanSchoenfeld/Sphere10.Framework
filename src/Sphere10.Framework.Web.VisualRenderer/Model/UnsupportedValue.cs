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
/// <summary>A value that has no element of its own, shown as text.</summary>
public sealed record UnsupportedValue : VisualValue {

	/// <summary>The text shown.</summary>
	[XmlAttribute("text"), DefaultValue("")]
	public string Text { get; init; } = "";

	/// <summary>What was wrong, for the author.</summary>
	[XmlAttribute("diagnostic")]
	public string Diagnostic { get; init; }
}