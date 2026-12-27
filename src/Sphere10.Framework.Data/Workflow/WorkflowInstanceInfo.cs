// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// What a <see cref="WorkflowOrchestrator"/> tells about one stored workflow instance at the time it was asked. It is a copy for screens,
/// reports and tests. Changing it changes nothing in the instance's file.
/// </summary>
public sealed class WorkflowInstanceInfo {

	/// <summary>The instance's identity.</summary>
	public Guid ID { get; init; }

	/// <summary>The name of the workflow the instance was started on.</summary>
	public string WorkflowName { get; init; }

	/// <summary>The version of the workflow the instance was started on.</summary>
	public int WorkflowVersion { get; init; }

	/// <summary>The number of the step of <c>Main</c> the instance is at. A new instance is at 0 until its first unit of work.</summary>
	public int Step { get; init; }

	/// <summary>The name of that step, or null when the workflow the instance was started on was not added to the orchestrator.</summary>
	public string StepName { get; init; }

	/// <summary>Where the instance is in its life.</summary>
	public WorkflowStatus Status { get; init; }

	/// <summary>How many times in a row the step the instance is at has thrown.</summary>
	public int Attempt { get; init; }

	/// <summary>The name of the trigger the instance was started with, when it was started with one.</summary>
	public string StartTrigger { get; init; }

	/// <summary>The UTC time the instance was started.</summary>
	public DateTime StartedOn { get; init; }

	/// <summary>The UTC time of the instance's latest unit of work.</summary>
	public DateTime UpdatedOn { get; init; }

	/// <summary>The UTC time from which the instance is due. A suspended instance has none.</summary>
	public DateTime? DueTime { get; init; }

	/// <summary>The instance's latest units of work, oldest first.</summary>
	public WorkflowHistoryRecord[] History { get; init; }
}
