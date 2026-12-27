// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Forms;

/// <summary>A problem found reading form markup, at the place in the markup where it is.</summary>
/// <param name="Severity">How much it matters.</param>
/// <param name="Line">The line, counted from 1, or 0 when the problem has no place.</param>
/// <param name="Column">The column, counted from 1, or 0 when the problem has no place.</param>
/// <param name="Message">What is wrong, for the markup's author.</param>
public sealed record FormMarkupProblem(FormMarkupSeverity Severity, int Line, int Column, string Message) {

	/// <summary>
	/// Whether the problem is only that a part the form model does not know was left out: an unknown element or attribute, or text where none
	/// belongs. The rest is read as written, and <see cref="FormInspector"/> reports such a part as a warning. A part refused by safe markup is
	/// not one of them.
	/// </summary>
	public bool LeftOut { get; init; }

	/// <inheritdoc />
	public override string ToString() => Line > 0 ? $"Line {Line}, column {Column}: {Message}" : Message;
}
