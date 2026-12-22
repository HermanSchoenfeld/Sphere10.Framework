// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>What <see cref="FormInspector.Inspect"/> found in the text of a form.</summary>
/// <param name="Form">The form as it was read, with its old shapes turned into current ones, or null when the text could not be read.</param>
/// <param name="Problems">
/// Every problem found, in the order of the text, with those that have no place last. A form that could not be read has one,
/// which is where its reader stopped.
/// </param>
public sealed record FormInspection(Form Form, FormProblem[] Problems) {

	/// <summary>Whether any problem is an error, which means that the form cannot be bound as it is written.</summary>
	public bool HasErrors => Problems.Any(problem => problem.Severity == LogLevel.Error);
}
