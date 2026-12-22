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
/// <summary>Content that has no element of its own, shown as a notice.</summary>
public sealed record Unsupported : Block {

	/// <summary>The kind of content it stands for.</summary>
	[XmlAttribute("kind"), DefaultValue("unsupported")]
	public string Kind { get; init; } = "unsupported";

	/// <summary>The text shown in its place.</summary>
	[XmlAttribute("fallbackText"), DefaultValue("")]
	public string FallbackText { get; init; } = "";

	/// <summary>What was wrong, for the author.</summary>
	[XmlAttribute("diagnostic")]
	public string Diagnostic { get; init; }
}