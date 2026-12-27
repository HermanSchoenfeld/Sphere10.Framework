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
/// What a workflow's <c>OnError</c> handler asks for after a step of <c>Main</c> has thrown and its transaction has been rolled back.
/// A workflow without a handler suspends its instance.
/// </summary>
public sealed class WorkflowErrorAction {

	/// <summary>Creates an action of the given kind with the interval a retry waits.</summary>
	private WorkflowErrorAction(WorkflowErrorActionKind kind, TimeSpan interval = default) {
		Kind = kind;
		Interval = interval;
	}

	/// <summary>Takes the instance off the schedule until it is resumed or terminated.</summary>
	public static WorkflowErrorAction Suspend { get; } = new(WorkflowErrorActionKind.Suspend);

	/// <summary>Ends the instance, which deletes it.</summary>
	public static WorkflowErrorAction Terminate { get; } = new(WorkflowErrorActionKind.Terminate);

	/// <summary>What the action asks for.</summary>
	public WorkflowErrorActionKind Kind { get; }

	/// <summary>How long a <see cref="WorkflowErrorActionKind.RetryAfter"/> action waits before the failed step executes again.</summary>
	public TimeSpan Interval { get; }

	/// <summary>Executes the failed step again once the interval has passed.</summary>
	public static WorkflowErrorAction RetryAfter(TimeSpan interval) {
		Guard.Argument(interval >= TimeSpan.Zero, nameof(interval), "A step cannot be retried in the past");
		return new WorkflowErrorAction(WorkflowErrorActionKind.RetryAfter, interval);
	}
}
