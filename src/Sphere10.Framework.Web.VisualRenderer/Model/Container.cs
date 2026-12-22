// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Xml.Serialization;

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A block that holds blocks. Its blocks are its content in the markup, and it may name the themes that draw it.</summary>
public abstract record Container : Block {

	/// <summary>
	/// The themes that draw this block and everything inside it, in their order: the first with the themes it bases on, and each later one with
	/// its own definitions. Empty keeps the themes in force. The renderer gives the names no meaning of its own.
	/// </summary>
	[XmlAttribute("themes")]
	public string[] Themes { get; init; } = [];

	/// <summary>The blocks inside, in order. Their elements are the block vocabulary of <see cref="VisualMarkup"/>.</summary>
	[JsonProperty("fields", Order = 95)]
	public Block[] Children { get; init; } = [];

	public bool ShouldSerializeThemes() => Themes is { Length: > 0 };

	/// <summary>Whether <see cref="Children"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeChildren() => Children is { Length: > 0 };

	/// <summary>
	/// The blocks an old shape wrote inside a wrapper element such as <c>&lt;Fields&gt;</c>, kept apart until the reader adds them to
	/// <see cref="Children"/>: the serializer assigns <see cref="Children"/> only once the element ends, which would drop them.
	/// </summary>
	internal Block[] WrappedChildren { get; init; }
}
