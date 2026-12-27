// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>Drives a workflow's engine in tests the way the orchestrator drives it for a due instance.</summary>
internal static class WorkflowTestExtensions {

	/// <summary>
	/// Starts an instance and runs its first unit of work, in which it arrives at the first step of <c>Main</c> it rests at. The orchestrator
	/// does the same in two transactions.
	/// </summary>
	public static async Task<WorkflowInstance<TState>> StartAndArriveAsync<TState>(
		this WorkflowDefinition<TState> definition,
		TState state,
		Enum startTrigger,
		DateTime now
	)
		where TState : class {
		var instance = definition.Start(state, startTrigger, Guid.NewGuid(), now);
		await definition.RunAsync(instance, now);
		return instance;
	}

	/// <summary>
	/// Runs the instance's steps one unit of work at a time for as long as it is active and due. An instance that is still due
	/// after a thousand units fails the test, so a workflow that never comes to rest cannot hang the run.
	/// </summary>
	public static async Task RunWhileDueAsync<TState>(this WorkflowDefinition<TState> definition, WorkflowInstance<TState> instance, DateTime now)
		where TState : class {
		for (var units = 0; instance.Status == WorkflowStatus.Active && instance.DueTime <= now; units++) {
			Assert.That(units, Is.LessThan(1000), "The workflow did not come to rest");
			await definition.RunAsync(instance, now);
		}
	}
}
