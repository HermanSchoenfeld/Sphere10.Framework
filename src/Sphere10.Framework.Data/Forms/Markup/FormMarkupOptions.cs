// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework.Data.Forms;

/// <summary>How <see cref="FormMarkup"/> reads markup.</summary>
public sealed record FormMarkupOptions {

	/// <summary>Reads forms that a product writes itself.</summary>
	public static FormMarkupOptions Full { get; } = new();

	/// <summary>
	/// Reads forms that strangers write: a link or picture may go only to an http, https or mailto address or to an anchor (#name) of the page,
	/// and a token is refused.
	/// </summary>
	public static FormMarkupOptions Safe { get; } = new() { IsSafe = true };

	/// <summary>Whether markup is held to the rules for markup that strangers write.</summary>
	public bool IsSafe { get; init; }

	/// <summary>
	/// The themes that the markup may name, or null to accept any name. A theme that the set does not hold is reported as a warning at its place.
	/// </summary>
	public IReadOnlySet<string> Themes { get; init; }
}
