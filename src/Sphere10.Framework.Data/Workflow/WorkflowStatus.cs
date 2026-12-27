// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Workflow;

/// <summary>Where a workflow instance is in its life.</summary>
public enum WorkflowStatus {

	/// <summary>The instance is on the schedule and runs when its job is due.</summary>
	Active,

	/// <summary>The instance failed at a step and waits to be resumed or terminated. It holds no job.</summary>
	Suspended,

	/// <summary>The instance reached the end of <c>Main</c>. The orchestrator deletes it in the same transaction.</summary>
	Completed,

	/// <summary>The instance was ended by its error handler or by a caller. The orchestrator deletes it in the same transaction.</summary>
	Terminated
}
