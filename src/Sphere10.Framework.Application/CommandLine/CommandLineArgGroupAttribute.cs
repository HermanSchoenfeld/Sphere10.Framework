// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Application;

/// <summary>
/// Declares the policy of an arg group on a command or command-line class, for example that a line gives exactly one of its commands. The args
/// join the group through <see cref="CommandLineArgAttribute.Group"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class CommandLineArgGroupAttribute : Attribute {

	/// <summary>Declares the group <paramref name="name"/> with its policy.</summary>
	public CommandLineArgGroupAttribute(string name, CommandLineArgGroupPolicy policy) {
		Guard.ArgumentNotNullOrWhitespace(name, nameof(name));
		Name = name;
		Policy = policy;
	}

	/// <summary>The group's name, as the args' <see cref="CommandLineArgAttribute.Group"/> gives it.</summary>
	public string Name { get; }

	/// <summary>How many args of the group a line must give.</summary>
	public CommandLineArgGroupPolicy Policy { get; }
}
