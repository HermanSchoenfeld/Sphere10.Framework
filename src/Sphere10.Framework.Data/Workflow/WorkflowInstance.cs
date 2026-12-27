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
/// The stored record of one workflow instance, and the object the workflow's state machine works on. It holds where the instance is, when
/// it is due next, the state its steps share and its history.
/// </summary>
/// <remarks>
/// Every instance has an Object Space file of its own, which holds this record and the state object and nothing else. The record can be
/// read without knowing the class of the state, which is how the orchestrator finds out what a file is. A <c>statelessBuilder</c> callback
/// can take the record as its second argument, for hooks that need <see cref="State"/>.
/// </remarks>
/// <typeparam name="TState">The class of the state every step of the workflow receives.</typeparam>
[AutoDirty(nameof(Dirty))]
public partial class WorkflowInstance<TState> : IWorkflowInstance
	where TState : class {

	/// <summary>
	/// The stored members of this record and of the state, as the build that started the instance wrote them. A build whose classes have
	/// other members cannot read the state, and finds that out here.
	/// </summary>
	public partial string Layout { get; set; }

	/// <summary>The instance's identity, which is also the name of its file.</summary>
	public partial Guid ID { get; set; }

	/// <summary>The name of the workflow the instance was started on.</summary>
	public partial string WorkflowName { get; set; }

	/// <summary>The version of the workflow the instance was started on.</summary>
	public partial int WorkflowVersion { get; set; }

	/// <summary>The fingerprint of the steps the instance was started on, which tells a changed definition from the one that started it.</summary>
	public partial string StepFingerprint { get; set; }

	/// <summary>
	/// The ID of the instance whose step or trigger block started this one, or null when it was started from outside a unit of work. It is
	/// an ID and not a reference, because the other instance is in another file.
	/// </summary>
	public partial Guid? StartedBy { get; set; }

	/// <summary>The number of the unit of work of <see cref="StartedBy"/> that started this instance. The start counts once that unit has committed.</summary>
	public partial int StartedInUnit { get; set; }

	/// <summary>How many units of work the instance has committed since it was started.</summary>
	public partial int UnitsOfWork { get; set; }

	/// <summary>The number of the step of <c>Main</c> the instance is at. It is the position of the workflow's state machine.</summary>
	public partial int Step { get; set; }

	/// <summary>Where the instance is in its life.</summary>
	public partial WorkflowStatus Status { get; set; }

	/// <summary>How many times in a row the step the instance is at has thrown.</summary>
	public partial int Attempt { get; set; }

	/// <summary>The name of the trigger the instance was started with, when it was started with one.</summary>
	public partial string StartTrigger { get; set; }

	/// <summary>The UTC time the instance was started.</summary>
	public partial DateTime StartedOn { get; set; }

	/// <summary>The UTC time of the instance's latest unit of work.</summary>
	public partial DateTime UpdatedOn { get; set; }

	/// <summary>The UTC time from which the instance is due. An active instance always has one and a suspended instance has none.</summary>
	public partial DateTime? DueTime { get; set; }

	/// <summary>The instance's latest units of work, oldest first.</summary>
	public partial WorkflowHistoryRecord[] History { get; set; }

	/// <summary>
	/// The state every step, condition and delay of the workflow receives. It is a stored object of its own beside the record, which the
	/// orchestrator puts here when it opens the file.
	/// </summary>
	[Transient]
	public TState State { get; internal set; }

	/// <summary>Set when a member changes, so the Object Space saves the record without comparing it.</summary>
	[Transient]
	public bool Dirty { get; set; }

	/// <inheritdoc />
	object IWorkflowInstance.State => State;
}
