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
/// <summary>A gallery of cards, with buttons that filter them by badge. Its <see cref="Node.Id"/> prefixes the names of its badges.</summary>
public sealed record GalleryPage : PageBase {

	/// <summary>The filter buttons.</summary>
	[XmlArray("Badges"), XmlArrayItem("Badge")]
	public GalleryBadge[] Badges { get; init; } = [];

	public bool ShouldSerializeBadges() => Badges is { Length: > 0 };

	/// <summary>The cards, in order.</summary>
	[XmlElement("Card")]
	public Card[] Cards { get; init; } = [];
}