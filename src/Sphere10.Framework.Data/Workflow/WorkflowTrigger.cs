// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// The triggers the workflow builder fires at a workflow's state machine to drive its steps. A workflow's own triggers are values of its own
/// enums, so the two can never collide.
/// </summary>
public enum WorkflowTrigger {

	/// <summary>Executes the step the machine is at.</summary>
	Run,

	/// <summary>Moves to the step that follows.</summary>
	Next,

	/// <summary>Moves to the step whose number accompanies the trigger.</summary>
	GoTo
}
