// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Web.VisualRenderer;

public sealed record MediaBlock : VisualNode {
	public MediaType Type { get; init; }

	public string Url { get; init; } = "";

	public string FileName { get; init; } = "";

	public string AltText { get; init; } = "";

	public string Size { get; init; }

	public VisualInline[] Caption { get; init; } = Array.Empty<VisualInline>();

	public EmbedProvider Provider { get; init; }

	public string ProviderId { get; init; }

	/// <summary>The width the author gave the media, in CSS pixels, or null to let the page decide.</summary>
	public int? Width { get; init; }

	/// <summary>The height the author gave the media, in CSS pixels, or null to follow from its width.</summary>
	public int? Height { get; init; }

	/// <summary>The height of the media divided by its width, or null when unknown. It keeps the media's place on the page before it loads.</summary>
	public double? AspectRatio { get; init; }

	/// <summary>Where the media stands when it is narrower than its container.</summary>
	public MediaAlignment Alignment { get; init; }

	/// <summary>How wide the media is in relation to its page.</summary>
	public MediaSpan Span { get; init; }
}
