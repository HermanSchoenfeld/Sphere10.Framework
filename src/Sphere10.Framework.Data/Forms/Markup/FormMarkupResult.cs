// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework.Data.Forms;

/// <summary>What reading form markup gave: the form, and the problems found in the markup.</summary>
public sealed record FormMarkupResult {

	/// <summary>The form that the markup describes, or null when the markup holds no form that could be read.</summary>
	public Form Form { get; init; }

	/// <summary>The problems, in the order of their places in the markup.</summary>
	public IReadOnlyList<FormMarkupProblem> Problems { get; init; } = [];

	/// <summary>Whether a problem left part of the markup out or stopped it being read.</summary>
	public bool HasErrors => Problems.Any(problem => problem.Severity == FormMarkupSeverity.Error);
}
