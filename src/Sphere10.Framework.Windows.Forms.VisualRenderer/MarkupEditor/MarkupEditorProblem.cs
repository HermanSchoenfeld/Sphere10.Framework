// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>Something for the author to fix or look at in the text of a markup editor, which the editor lists and moves its caret to.</summary>
/// <param name="Severity">
/// How much it matters. <see cref="LogLevel.Error"/> is text that cannot be used as it is, and <see cref="LogLevel.Warning"/> and
/// <see cref="LogLevel.Info"/> are remarks on text that can.
/// </param>
/// <param name="Line">The line, counted from 1, or 0 when the problem has no place.</param>
/// <param name="Column">The column, counted from 1, or 0 when the problem has no place.</param>
/// <param name="Message">What is wrong, in words the author can act on.</param>
public sealed record MarkupEditorProblem(LogLevel Severity, int Line, int Column, string Message) {

	/// <summary>Whether the problem stops the text being used as it is.</summary>
	public bool IsError => Severity == LogLevel.Error;

	/// <summary>
	/// The problem of a page's markup, as its reader reported it. What the reader left out and read on without is a warning, as it is for a
	/// form, because the rest of the text is used.
	/// </summary>
	/// <param name="problem">A problem of <see cref="VisualMarkupResult.Problems"/>.</param>
	public static MarkupEditorProblem From(VisualMarkupProblem problem)
		=> new(
			problem.Severity == VisualMarkupSeverity.Error && !problem.LeftOut ? LogLevel.Error : LogLevel.Warning,
			problem.Line,
			problem.Column,
			problem.Message
		);

	/// <summary>The problem of a form's text, as its inspector reported it.</summary>
	/// <param name="problem">A problem of <see cref="FormInspection.Problems"/>.</param>
	public static MarkupEditorProblem From(FormProblem problem) => new(problem.Severity, problem.Line, problem.Column, problem.Message);
}
