// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// Refers to one workflow instance of a <see cref="WorkflowOrchestrator"/> by its ID, for code that fires triggers at it. A handle loads
/// nothing and stays valid after the instance has ended, when its triggers are no longer accepted.
/// </summary>
public sealed class WorkflowHandle {
	private readonly WorkflowOrchestrator _orchestrator;

	/// <summary>Creates a handle to the instance with the given ID.</summary>
	internal WorkflowHandle(WorkflowOrchestrator orchestrator, Guid id) {
		_orchestrator = orchestrator;
		ID = id;
	}

	/// <summary>The instance's identity.</summary>
	public Guid ID { get; }

	/// <summary>Fires the trigger at the instance, which is <see cref="WorkflowOrchestrator.FireTriggerAsync"/> with this handle's ID.</summary>
	/// <returns>False when the instance has ended, is not active or does not accept the trigger where it is.</returns>
	public Task<bool> FireTriggerAsync(Enum trigger)
		=> _orchestrator.FireTriggerAsync(ID, trigger);
}
