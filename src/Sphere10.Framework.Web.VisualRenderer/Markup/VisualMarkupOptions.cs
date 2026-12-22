// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>How <see cref="VisualMarkup"/> reads markup.</summary>
public sealed record VisualMarkupOptions {

	/// <summary>Reads every element, for pages that a product builds itself.</summary>
	public static VisualMarkupOptions Full { get; } = new();

	/// <summary>Reads markup that strangers write, with <see cref="VisualMarkupVocabulary.Safe"/>.</summary>
	public static VisualMarkupOptions Safe { get; } = new() { Vocabulary = VisualMarkupVocabulary.Safe };

	/// <summary>The elements that may be used.</summary>
	public VisualMarkupVocabulary Vocabulary { get; init; } = VisualMarkupVocabulary.Full;

	/// <summary>
	/// The themes that the markup may name, or null to accept any name. A theme or separator that the catalog does not hold is reported as a
	/// warning at its place.
	/// </summary>
	public ThemeCatalog Themes { get; init; }
}
