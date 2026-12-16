// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;

namespace Sphere10.Framework.Application;

/// <summary>
/// Something an author has to fix or look at in a form definition. It names the control it concerns and, when the definition was
/// read from text by <see cref="FormDefinition.Inspect"/>, the place in that text.
/// </summary>
public sealed record FormDefinitionProblem {

	/// <summary>
	/// How much the problem matters. <see cref="LogLevel.Error"/> is a definition that cannot be read or bound, and
	/// <see cref="LogLevel.Warning"/> is something in the text that is not read.
	/// </summary>
	public LogLevel Severity { get; init; } = LogLevel.Error;

	/// <summary>The problem in words an author can act on.</summary>
	public string Message { get; init; }

	/// <summary>
	/// The identifier of the control the problem concerns, or the name of the data source or the set of validation rules. A problem
	/// with a rule names the field or the set that holds the rule. Null for a problem that concerns none of these, or one that has
	/// no identifier.
	/// </summary>
	public string ControlID { get; init; }

	/// <summary>The line of the text the problem stands on, counted from one, or zero when it is not known.</summary>
	public int Line { get; init; }

	/// <summary>
	/// The column of that line, counted from one, or zero when it is not known. An element is placed at its opening bracket and an
	/// attribute at its name.
	/// </summary>
	public int Column { get; init; }

	/// <summary>The control, rule, data source or set of rules the problem concerns, or null for none. A place in a text is found by it.</summary>
	internal object Subject { get; init; }

	/// <summary>Creates an error about an object of a definition, named after the nearest control, data source or set of rules.</summary>
	/// <param name="subject">The object the problem concerns, or null for none.</param>
	/// <param name="message">The problem in words an author can act on.</param>
	/// <param name="owners">The objects the subject stands inside, the nearest first. The subject itself is asked before them.</param>
	internal static FormDefinitionProblem About(object subject, string message, params object[] owners) {
		// The nearest object an author knows by an identifier or a name gives the problem its own.
		var named = owners.Prepend(subject)
			.Select(candidate => candidate switch {
				FormControl control => (Found: true, ID: control.ID),
				FormDataSource source => (Found: true, ID: source.Name),
				FormValidationRules rules => (Found: true, ID: rules.Name),
				_ => (Found: false, ID: null)
			})
			.FirstOrDefault(candidate => candidate.Found);
		return new FormDefinitionProblem { Message = message, Subject = subject, ControlID = string.IsNullOrWhiteSpace(named.ID) ? null : named.ID };
	}
}
