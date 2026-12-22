// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A problem found reading markup, at the place in the markup where it is.</summary>
/// <param name="Severity">How much it matters.</param>
/// <param name="Line">The line, counted from 1, or 0 when the problem has no place.</param>
/// <param name="Column">The column, counted from 1, or 0 when the problem has no place.</param>
/// <param name="Message">What is wrong, for the markup's author.</param>
public sealed record VisualMarkupProblem(VisualMarkupSeverity Severity, int Line, int Column, string Message) {

	/// <summary>
	/// Whether the problem is only that a part the vocabulary does not know was left out: an unknown element or attribute, or text where
	/// none belongs. The rest is read as written. A reader whose own contract calls such parts warnings, as the forms module does, may
	/// report them so. A part refused by the safe vocabulary is not one of them.
	/// </summary>
	public bool LeftOut { get; init; }

	public override string ToString() => Line > 0 ? $"Line {Line}, column {Column}: {Message}" : Message;
}
