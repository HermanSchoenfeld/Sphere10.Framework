// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Sphere10.Framework.Data;

namespace Sphere10.Framework.Workflow.Tests;

/// <summary>
/// A running orchestrator over a folder, for one test. It remembers every committed unit of work the orchestrator announced, so a test can
/// wait for one whether it has already happened or not, and it shuts the orchestrator down when the test leaves it.
/// </summary>
internal sealed class OrchestratorRun : IAsyncDisposable {
	private readonly List<Change> _changes = new();
	private readonly List<Waiter> _waiters = new();

	/// <summary>Creates an orchestrator over the folder with the given workflows and runs it.</summary>
	public OrchestratorRun(string folder, params WorkflowDefinitionBase[] workflows)
		: this(Create(folder, workflows)) {
	}

	/// <summary>Runs an orchestrator that the test prepared itself, for example by importing another store into it.</summary>
	public OrchestratorRun(WorkflowOrchestrator orchestrator) {
		// The handler is in place before the first unit of work
		Orchestrator = orchestrator;
		Orchestrator.WorkflowChanged += (id, status, step) => {
			Waiter[] met;
			lock (_changes) {
				_changes.Add(new Change(id, status, step));
				met = _waiters.Where(waiter => waiter.Condition(id, status, step)).ToArray();
				met.ForEach(waiter => _waiters.Remove(waiter));
			}
			met.ForEach(waiter => waiter.Completion.TrySetResult(true));
		};
		Running = Orchestrator.RunAsync();
	}

	/// <summary>The orchestrator the test works with.</summary>
	public WorkflowOrchestrator Orchestrator { get; }

	/// <summary>The task of the orchestrator's <c>RunAsync</c>.</summary>
	public Task Running { get; }

	/// <summary>
	/// Gives the path of a store's folder, which does not exist yet, inside a new temporary folder, and the scope that deletes the latter.
	/// </summary>
	public static string NewFolder(out IDisposable cleanup) {
		var parent = Tools.FileSystem.GetTempEmptyDirectory(true);
		cleanup = Tools.Scope.DeleteDirOnDispose(parent);
		return Path.Combine(parent, "workflows");
	}

	/// <summary>Creates an orchestrator over the folder with the given workflows, without running it.</summary>
	public static WorkflowOrchestrator Create(string folder, params WorkflowDefinitionBase[] workflows) {
		var orchestrator = new WorkflowOrchestrator(new GuidFileStore(folder));
		workflows.ForEach(orchestrator.AddWorkflow);
		return orchestrator;
	}

	/// <summary>
	/// Waits until the orchestrator has announced a unit of work that meets the condition, which may already have happened. A wait of more
	/// than thirty seconds fails the test.
	/// </summary>
	public Task WhenAsync(Func<Guid, WorkflowStatus, int, bool> condition) {
		var waiter = new Waiter(condition, new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));
		lock (_changes) {
			if (_changes.Any(change => condition(change.ID, change.Status, change.Step)))
				return Task.CompletedTask;
			_waiters.Add(waiter);
		}
		return waiter.Completion.Task.WaitAsync(TimeSpan.FromSeconds(30));
	}

	/// <summary>Waits until the instance has been announced with the given status.</summary>
	public Task WhenAsync(Guid id, WorkflowStatus status)
		=> WhenAsync((changedID, changedStatus, _) => changedID == id && changedStatus == status);

	/// <summary>Waits until the instance has been announced as active at the given step.</summary>
	public Task WhenAtStepAsync(Guid id, int step)
		=> WhenAsync((changedID, changedStatus, changedStep) => changedID == id && changedStatus == WorkflowStatus.Active && changedStep == step);

	/// <summary>Gives the steps of the instance's announced units of work, in the order they were announced.</summary>
	public int[] Steps(Guid id) {
		lock (_changes)
			return _changes.Where(change => change.ID == id).Select(change => change.Step).ToArray();
	}

	/// <summary>Counts the units of work the orchestrator has announced for the instance with the given status.</summary>
	public int Count(Guid id, WorkflowStatus status) {
		lock (_changes)
			return _changes.Count(change => change.ID == id && change.Status == status);
	}

	/// <summary>Shuts the orchestrator down and waits until its last unit of work has ended.</summary>
	public async ValueTask DisposeAsync() {
		Orchestrator.NotifyShutdown();
		await Running.WaitAsync(TimeSpan.FromSeconds(30));
	}

	#region Inner Types

	/// <summary>One announced unit of work.</summary>
	private sealed record Change(Guid ID, WorkflowStatus Status, int Step);

	/// <summary>A wait for a unit of work that meets a condition.</summary>
	private sealed record Waiter(Func<Guid, WorkflowStatus, int, bool> Condition, TaskCompletionSource<bool> Completion);

	#endregion
}
