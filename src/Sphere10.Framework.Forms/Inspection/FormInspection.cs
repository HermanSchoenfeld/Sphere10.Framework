// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;

namespace Sphere10.Framework.Application;

/// <summary>What <see cref="FormDefinition.Inspect"/> found in the text of a definition.</summary>
/// <param name="Definition">The definition as it was read, or null when the text could not be read.</param>
/// <param name="Problems">
/// Every problem found, in the order of the text, with those that have no place last. A definition that could not be read has one,
/// which is where its reader stopped.
/// </param>
public sealed record FormDefinitionInspection(FormDefinition Definition, FormDefinitionProblem[] Problems) {

	/// <summary>Whether any problem is an error, which means that the definition cannot be bound as it is written.</summary>
	public bool HasErrors => Problems.Any(problem => problem.Severity == LogLevel.Error);
}
