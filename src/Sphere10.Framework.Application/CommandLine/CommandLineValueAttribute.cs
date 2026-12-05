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
/// Declares a property of a command-line class as a positional value, which becomes a System.CommandLine argument of the property's type. Values
/// are numbered from 0 in the order the line gives them, and only the last may be an array.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class CommandLineValueAttribute : Attribute {

	/// <summary>Declares the value at <paramref name="index"/>, which the help calls <paramref name="name"/>.</summary>
	public CommandLineValueAttribute(int index, string name) {
		Guard.ArgumentInRange(index, 0, int.MaxValue, nameof(index));
		Guard.ArgumentNotNullOrWhitespace(name, nameof(name));
		Index = index;
		Name = name;
	}

	/// <summary>The value's position among the values of its command, from 0.</summary>
	public int Index { get; }

	/// <summary>The name the help and the error messages give the value.</summary>
	public string Name { get; }

	/// <summary>The value's description in the help. Product tokens such as <c>{ProductName}</c> are resolved.</summary>
	public string HelpText { get; set; }

	/// <summary>The line must give the value.</summary>
	public bool Required { get; set; }

	/// <summary>The value taken when the line does not give it, of the property's type. A text default has its product tokens resolved.</summary>
	public object Default { get; set; }

	/// <summary>The fewest tokens an array value takes, or -1 for one when it is required and none otherwise.</summary>
	public int Min { get; set; } = -1;

	/// <summary>The most tokens an array value takes, or -1 for no limit.</summary>
	public int Max { get; set; } = -1;
}
