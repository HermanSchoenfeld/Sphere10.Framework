// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Application;

/// <summary>
/// A command of a command line: a class whose <see cref="CommandLineArgAttribute"/> and <see cref="CommandLineValueAttribute"/> properties are read
/// from the tokens that follow the command's name. A property of a command-line class whose type derives from this class is a command, and the
/// root class of the line is one too.
/// </summary>
/// <remarks>
/// A parse creates a command only when the line names it, so a command property is null when the line does not reach it. A command class needs a
/// public parameterless constructor unless <see cref="CommandLineArguments.CreateCommand(Type)"/> is overridden.
/// </remarks>
public abstract class CommandLine {
	private readonly HashSet<string> _specified = new(StringComparer.Ordinal);

	/// <summary>The command that the line named before this one, or null for the root.</summary>
	public CommandLine Parent { get; internal set; }

	/// <summary>The root of the line, whose properties hold the args given before the first command and the global args.</summary>
	public CommandLineArguments Arguments { get; internal set; }

	/// <summary>
	/// Says whether the line gave the arg or value held by <paramref name="propertyName"/>, which tells a value the line gave from a default.
	/// A command property was specified when the line named the command.
	/// </summary>
	public bool WasSpecified(string propertyName) => _specified.Contains(propertyName);

	/// <summary>
	/// Checks rules that span several args of this command after they are read, such as an arg that only applies with another. Each message
	/// returned is reported as a mistake of the line. Commands are checked from the root down to the command the line ends on.
	/// </summary>
	protected virtual IEnumerable<string> Validate() => Array.Empty<string>();

	/// <summary>Runs <see cref="Validate"/> for the parse, which reaches a command's protected check through this member.</summary>
	internal IEnumerable<string> RunValidation() => Validate() ?? Array.Empty<string>();

	/// <summary>Records that the line gave the arg, value or command held by <paramref name="propertyName"/>.</summary>
	internal void MarkSpecified(string propertyName) => _specified.Add(propertyName);
}
