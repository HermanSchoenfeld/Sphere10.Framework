// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// The values of a form by field identifier. Every value is text in the invariant format of its kind of field, which keeps a
/// submission readable by anything that stores text. A check list holds its chosen options one per line.
/// </summary>
public class FormValues : Dictionary<string, string> {

	/// <summary>The character between the chosen options in the value of a check list.</summary>
	public const char ListSeparator = '\n';

	/// <summary>Creates an empty set of values.</summary>
	public FormValues()
		: base(StringComparer.Ordinal) {
	}

	/// <summary>Creates a set that holds a copy of other values.</summary>
	/// <param name="values">The values to copy, by field identifier.</param>
	public FormValues(IDictionary<string, string> values)
		: base(values, StringComparer.Ordinal) {
	}

	/// <summary>The chosen options a check list's value holds.</summary>
	/// <param name="value">The value, or null for none.</param>
	public static string[] SplitList(string value)
		=> (value ?? string.Empty).Split(ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

	/// <summary>The value of a check list with the given options chosen.</summary>
	/// <param name="chosen">The values of the chosen options.</param>
	public static string JoinList(IEnumerable<string> chosen) => string.Join(ListSeparator, chosen);
}
