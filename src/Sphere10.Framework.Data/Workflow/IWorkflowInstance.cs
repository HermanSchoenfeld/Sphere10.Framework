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
/// What a <see cref="WorkflowInstance{TState}"/> holds besides the class of its state, for code that handles instances of every workflow
/// alike. The orchestrator schedules, describes and suspends instances through it.
/// </summary>
internal interface IWorkflowInstance {

	/// <summary>The stored members of the record and of the state, as the build that started the instance wrote them.</summary>
	string Layout { get; }

	/// <summary>The instance's identity.</summary>
	Guid ID { get; }

	/// <summary>The name of the workflow the instance was started on.</summary>
	string WorkflowName { get; }

	/// <summary>The version of the workflow the instance was started on.</summary>
	int WorkflowVersion { get; }

	/// <summary>The fingerprint of the steps the instance was started on.</summary>
	string StepFingerprint { get; }

	/// <summary>The ID of the instance whose unit of work started this one, or null.</summary>
	Guid? StartedBy { get; set; }

	/// <summary>The number of that unit of work.</summary>
	int StartedInUnit { get; set; }

	/// <summary>How many units of work the instance has committed since it was started.</summary>
	int UnitsOfWork { get; set; }

	/// <summary>The number of the step of <c>Main</c> the instance is at.</summary>
	int Step { get; }

	/// <summary>Where the instance is in its life.</summary>
	WorkflowStatus Status { get; set; }

	/// <summary>How many times in a row the step the instance is at has thrown.</summary>
	int Attempt { get; }

	/// <summary>The name of the trigger the instance was started with, when it was started with one.</summary>
	string StartTrigger { get; }

	/// <summary>The UTC time the instance was started.</summary>
	DateTime StartedOn { get; }

	/// <summary>The UTC time of the instance's latest unit of work.</summary>
	DateTime UpdatedOn { get; set; }

	/// <summary>The UTC time from which the instance is due. A suspended instance has none.</summary>
	DateTime? DueTime { get; set; }

	/// <summary>The state every step of the workflow receives, whatever its class. It is null when only the record was read.</summary>
	object State { get; }

	/// <summary>The instance's latest units of work, oldest first.</summary>
	WorkflowHistoryRecord[] History { get; }
}
