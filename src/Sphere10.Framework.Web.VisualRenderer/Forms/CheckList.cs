// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>A field whose options are each ticked or not. Its value holds the chosen options' values, one per line.</summary>
public sealed record CheckList : ChoiceField {

	/// <summary>The character between the chosen options in the value.</summary>
	public const char Separator = '\n';

	/// <summary>The chosen options a value holds.</summary>
	/// <param name="value">The value, or null for none.</param>
	public static string[] Split(string value)
		=> (value ?? string.Empty).Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

	/// <summary>The value with the given options chosen.</summary>
	/// <param name="chosen">The values of the chosen options.</param>
	public static string Join(IEnumerable<string> chosen) => string.Join(Separator, chosen);
}