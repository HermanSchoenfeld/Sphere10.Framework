// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Xml.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>One phrase of a <see cref="TypedText"/>.</summary>
public sealed record Phrase {

	/// <summary>The text: strings and <see cref="Inline"/> elements, in order.</summary>
	public object[] Content { get; init; } = [];

	/// <summary>Whether it has no text.</summary>
	[XmlIgnore]
	public bool IsEmpty => Content is not { Length: > 0 };
}
