// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>How the cards of a gallery or board look.</summary>
public sealed record DatabaseCard {

	/// <summary>Where the image at the top of a card comes from.</summary>
	public DatabaseCardCover Cover { get; init; }

	/// <summary>The key of the files column whose first image is the cover, when <see cref="Cover"/> is <see cref="DatabaseCardCover.Column"/>.</summary>
	public string CoverColumn { get; init; }

	/// <summary>How large the cards are.</summary>
	public DatabaseCardSize Size { get; init; } = DatabaseCardSize.Medium;

	/// <summary>Whether the cover shows the whole image inside the card instead of filling the card and cropping the image.</summary>
	public bool FitCover { get; init; }

	/// <summary>Whether the properties of a card run on in one line instead of each taking a line.</summary>
	public bool Compact { get; init; }
}
