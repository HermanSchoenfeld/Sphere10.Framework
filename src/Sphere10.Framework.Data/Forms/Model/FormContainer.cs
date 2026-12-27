// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Data.Forms;

/// <summary>A block that holds other blocks, such as a section, a repeater, a row of columns or the success message.</summary>
public abstract record FormContainer : FormBlock {

	/// <summary>The themes the block is drawn with, which markup writes in its <c>themes</c> attribute.</summary>
	[XmlAttribute("themes")]
	public string[] Themes { get; init; } = [];

	/// <summary>The blocks it holds, in the order they are drawn.</summary>
	[JsonProperty("fields", Order = 95)]
	public FormBlock[] Children { get; init; } = [];

	/// <summary>Whether <see cref="Themes"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeThemes() => Themes is { Length: > 0 };

	/// <summary>Whether <see cref="Children"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeChildren() => Children is { Length: > 0 };

	/// <summary>The blocks that old shapes wrote inside a wrapper element, which <see cref="FormMarkup"/> adds to <see cref="Children"/>.</summary>
	internal FormBlock[] WrappedChildren { get; init; }
}
