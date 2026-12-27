// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Generators;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// One entry in the history a workflow instance keeps of its own units of work: its start, each step of <c>Main</c>, each trigger and each
/// error. The workflow's history limit caps how many an instance keeps.
/// </summary>
[AutoDirty(nameof(Dirty))]
public partial class WorkflowHistoryRecord {

	/// <summary>The UTC time of the unit of work.</summary>
	public partial DateTime Time { get; set; }

	/// <summary>What happened.</summary>
	public partial WorkflowHistoryKind Kind { get; set; }

	/// <summary>The number of the step the instance was at when the unit of work began.</summary>
	public partial int Step { get; set; }

	/// <summary>The step's name, or the trigger's name for a trigger.</summary>
	public partial string Name { get; set; }

	/// <summary>The error and what the error handler asked for, when the record is an error.</summary>
	public partial string Detail { get; set; }

	/// <summary>Set when a member changes, so the Object Space saves the record without comparing it.</summary>
	[Transient]
	public bool Dirty { get; set; }
}
