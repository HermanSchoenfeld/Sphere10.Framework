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

/// <summary>
/// A heading that types its phrases one after another, deleting each before the next: <c>&lt;TypedText level="3"&gt;&lt;Phrase&gt;Experts in
/// &lt;Bold&gt;Technology&lt;/Bold&gt;&lt;/Phrase&gt;&lt;Phrase&gt;…&lt;/Phrase&gt;&lt;/TypedText&gt;</c>. The renderer gives the themes the phrases
/// both apart and joined.
/// </summary>
public sealed record TypedText : Block {

	/// <summary>The level of the heading, from 1 to 4.</summary>
	[XmlAttribute("level"), DefaultValue(1)]
	public int Level { get; init; } = 1;

	/// <summary>The colour of the text or of its background.</summary>
	[XmlAttribute("color"), DefaultValue(Color.Default)]
	public Color Color { get; init; }

	/// <summary>The phrases, in the order they are typed.</summary>
	[XmlElement("Phrase")]
	public Phrase[] Phrases { get; init; } = [];
}
