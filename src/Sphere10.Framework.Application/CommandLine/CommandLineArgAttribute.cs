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
/// Declares a property of a command-line class as an arg, under the exact name the line uses (with any <c>-</c> or <c>--</c> it has). The arg
/// becomes a System.CommandLine option of the property's type, or a command when the property is a <see cref="CommandLine"/>.
/// </summary>
/// <remarks>
/// A <see cref="bool"/> is a switch, a <see cref="Nullable{T}"/> of <see cref="bool"/> takes an optional true or false, and an array or sequence
/// takes its values up to the next name. An arg the line does not name takes <see cref="Default"/>, or its property's initial value when it has
/// no <see cref="Default"/>. An array the line does not name is empty, never null.
/// </remarks>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class CommandLineArgAttribute : Attribute {

	/// <summary>Declares the arg <paramref name="name"/>, which the line may also give as any of <paramref name="aliases"/>.</summary>
	public CommandLineArgAttribute(string name, params string[] aliases) {
		Guard.ArgumentNotNullOrWhitespace(name, nameof(name));
		Name = name;
		Aliases = aliases ?? Array.Empty<string>();
	}

	/// <summary>The name, exactly as the line gives it, such as <c>pull</c>, <c>--path</c> or <c>-p</c>.</summary>
	public string Name { get; }

	/// <summary>Other names the line may give for the arg, exactly as written.</summary>
	public string[] Aliases { get; }

	/// <summary>The arg's description in the help. Product tokens such as <c>{ProductName}</c> are resolved.</summary>
	public string HelpText { get; set; }

	/// <summary>The placeholder the help shows for the arg's value. An enumeration shows its names when this is not set.</summary>
	public string HelpName { get; set; }

	/// <summary>The line must give the arg.</summary>
	public bool Required { get; set; }

	/// <summary>The help does not show the arg, which the line can still give.</summary>
	public bool Hidden { get; set; }

	/// <summary>The line may give the arg after any of the commands below the one that declares it, as well as directly after that command.</summary>
	public bool Global { get; set; }

	/// <summary>The value the arg takes when the line does not name it, of the property's type. A text default has its product tokens resolved.</summary>
	public object Default { get; set; }

	/// <summary>The group the arg belongs to. The group's <see cref="CommandLineArgGroupAttribute"/> says how many of its args a line must give.</summary>
	public string Group { get; set; }

	/// <summary>The fewest values an array arg takes when it is named, or -1 for one.</summary>
	public int Min { get; set; } = -1;

	/// <summary>The most values an array arg takes, or -1 for no limit.</summary>
	public int Max { get; set; } = -1;
}
