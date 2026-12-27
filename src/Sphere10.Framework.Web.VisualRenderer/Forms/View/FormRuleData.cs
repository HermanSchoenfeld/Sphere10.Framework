// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// A rule a field's value must meet, with its message already resolved, so that the page shows the text the server would send back.
/// <see cref="Type"/> names the rule as a form definition does (<c>length</c>, <c>range</c>, <c>pattern</c>, <c>count</c>,
/// <c>equalTo</c>, <c>file</c> or <c>custom</c>), and only the parameters of that rule are set.
/// </summary>
/// <remarks>The page checks the rules it knows. A custom rule is the server's alone, and its message arrives after the post.</remarks>
public sealed record FormRuleData {
	/// <summary>The rule's name as a form definition writes it.</summary>
	public string Type { get; init; } = "";

	/// <summary>The resolved message shown when the rule fails.</summary>
	public string Message { get; init; } = "";

	/// <summary>The least length or count, or the least value of a range, written as the field writes its values.</summary>
	public string Min { get; init; }

	/// <summary>The greatest length or count, or the greatest value of a range, written as the field writes its values.</summary>
	public string Max { get; init; }

	/// <summary>The regular expression of a pattern rule, matched against the whole value.</summary>
	public string Pattern { get; init; }

	/// <summary>The field whose value an equalTo rule compares with.</summary>
	public string Field { get; init; }

	/// <summary>The media types and file name endings a file rule accepts, separated by commas.</summary>
	public string Accept { get; init; }

	/// <summary>The size in bytes that a file rule's file may not exceed, or null for no limit.</summary>
	public long? MaxBytes { get; init; }

	/// <summary>The name of a custom rule.</summary>
	public string Name { get; init; }
}
