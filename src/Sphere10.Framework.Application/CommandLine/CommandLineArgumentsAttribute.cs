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
/// Describes the product that a <see cref="CommandLineArguments{TSelf}"/> class reads the command line of. The texts may hold tokens such as
/// <c>{ProductName}</c>, which <c>Tools.Text.FormatEx</c> resolves through the started Framework's token resolvers when the header, the version
/// and the help are written. Without the attribute every text takes its default.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class CommandLineArgumentsAttribute : Attribute {

	/// <summary>The product's name in the header and the version. Defaults to <c>{ProductName}</c>.</summary>
	public string Product { get; set; } = "{ProductName}";

	/// <summary>The product's version in the header and the version. Defaults to <c>{ProductVersion}</c>.</summary>
	public string Version { get; set; } = "{ProductVersion}";

	/// <summary>The copyright line of the header. Defaults to <c>{CopyrightNotice}</c>.</summary>
	public string Copyright { get; set; } = "{CopyrightNotice}";

	/// <summary>The description the help shows for the product. Defaults to <c>{ProductDescription}</c>.</summary>
	public string Description { get; set; } = "{ProductDescription}";
}
