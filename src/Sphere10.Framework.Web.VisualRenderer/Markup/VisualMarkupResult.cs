// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>What reading markup gave: the page, and the problems found in the markup.</summary>
public sealed record VisualMarkupResult {

	/// <summary>The page or other root that the markup describes, or null when the markup could not be read.</summary>
	public Node Root { get; init; }

	/// <summary>Whether the markup had no root, so that its content was placed in a <see cref="Page"/> made for it.</summary>
	public bool IsImplicit { get; init; }

	/// <summary>The problems, in the order of their places in the markup.</summary>
	public IReadOnlyList<VisualMarkupProblem> Problems { get; init; } = [];

	/// <summary>Whether a problem left part of the markup out or stopped it being read.</summary>
	public bool HasErrors => Problems.Any(problem => problem.Severity == VisualMarkupSeverity.Error);
}
