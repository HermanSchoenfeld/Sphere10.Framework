// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// Reads the layout a stored instance was written with in the names of this build. A layout names the classes of the record and the state
/// with their namespaces. The library's own classes were in the namespace <c>Sphere10.Framework.Workflow</c> of their own package until
/// Framework 3.3.0 moved them into Sphere10.Framework.Data, so a file written before that names them there. Those names are read as the
/// current ones, and the instance keeps matching its workflow. The classes of a product keep their names, because nothing renamed them.
/// </summary>
internal static class WorkflowLayout {

	/// <summary>The namespace the library's classes had before the move.</summary>
	private const string FormerNamespace = "Sphere10.Framework.Workflow.";

	/// <summary>A class directly in the former namespace, with its generic arity. A longer name such as a product's namespace is not one.</summary>
	private static readonly Regex FormerName = new(@"(?<![\w.`+])Sphere10\.Framework\.Workflow\.(?<name>[A-Za-z_]\w*(?:`\d+)?)(?![\w`])", RegexOptions.CultureInvariant);

	/// <summary>The names of the library's classes, which are the classes the former namespace held.</summary>
	private static readonly HashSet<string> LibraryClasses = typeof(WorkflowLayout)
		.Assembly
		.GetTypes()
		.Where(type => !type.IsNested && type.Namespace == typeof(WorkflowLayout).Namespace)
		.Select(type => type.Name)
		.ToHashSet(StringComparer.Ordinal);

	/// <summary>Gives a stored layout with the library's classes named as this build names them.</summary>
	/// <param name="stored">The layout as the file holds it.</param>
	public static string Read(string stored) {
		// A layout written since the move names nothing in the former namespace
		if (stored == null || !stored.Contains(FormerNamespace, StringComparison.Ordinal))
			return stored;
		return FormerName.Replace(
			stored,
			match => LibraryClasses.Contains(match.Groups["name"].Value) ? $"{typeof(WorkflowLayout).Namespace}.{match.Groups["name"].Value}" : match.Value
		);
	}
}
