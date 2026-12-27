// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;

namespace Sphere10.Framework.Data.Forms;

/// <summary>Text with inline elements that stands in an element of its own, such as the caption of a <see cref="FormImage"/>.</summary>
public sealed record FormRichText {

	/// <summary>The text: strings and inline elements.</summary>
	public object[] Content { get; init; } = [];

	/// <summary>Whether the text is empty.</summary>
	[XmlIgnore]
	public bool IsEmpty => Content is not { Length: > 0 };
}
