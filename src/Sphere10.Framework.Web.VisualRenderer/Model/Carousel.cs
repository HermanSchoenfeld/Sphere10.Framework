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

/// <summary>Slides that take turns in one place, such as the banner at the top of a website. Each <see cref="Slide"/> is one of them.</summary>
public sealed record Carousel : Block {

	/// <summary>The slides, in the order they show.</summary>
	[XmlElement("Slide")]
	public Slide[] Slides { get; init; } = [];
}
