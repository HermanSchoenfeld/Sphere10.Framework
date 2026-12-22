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
/// <summary>One entry of a <see cref="TableOfContents"/>. Its text is the entry's title.</summary>
public sealed record TableOfContentsEntry {

	/// <summary>The entry's title.</summary>
	[XmlText]
	public string Label { get; init; } = "";

	/// <summary>The level of the heading it leads to, from 1.</summary>
	[XmlAttribute("level"), DefaultValue(1)]
	public int Level { get; init; } = 1;

	/// <summary>The address it leads to.</summary>
	[XmlAttribute("url")]
	public string Url { get; init; }

	/// <summary>The entry's icon: an emoji or the address of a picture.</summary>
	[XmlAttribute("icon")]
	public string Icon { get; init; }

	/// <summary>Whether the entry can be reached.</summary>
	[XmlAttribute("available"), DefaultValue(true)]
	public bool Available { get; init; } = true;
}