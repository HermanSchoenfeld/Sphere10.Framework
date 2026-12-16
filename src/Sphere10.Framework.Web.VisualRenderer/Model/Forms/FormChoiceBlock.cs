// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// A drop-down, radio list or check list of a form. The options written into it are drawn with the page. A list the page fetches for
/// itself, because it changes between publishes or depends on another field, carries the <see cref="Source"/> to fetch it from.
/// </summary>
/// <remarks>The value of a check list holds one chosen option per line.</remarks>
public sealed record FormChoiceBlock : FormFieldBlock {
	/// <summary>How the options are shown.</summary>
	public FormChoiceKind Kind { get; init; }

	/// <summary>The options, in the order they are shown.</summary>
	public FormOptionData[] Options { get; init; } = Array.Empty<FormOptionData>();

	/// <summary>Where the page fetches the options from, or null when they are all written into it.</summary>
	public FormSourceData Source { get; init; }
}
