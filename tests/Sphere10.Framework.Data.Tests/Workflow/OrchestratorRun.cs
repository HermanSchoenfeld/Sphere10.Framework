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
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Data;
using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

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

	/// <summary>
	/// Asks the orchestrator to stop from inside its announcement of the first unit of work that meets the condition. The instance is put on
	/// the schedule only after its announcement, so it does not run on this orchestrator again, however long the test takes. A test uses it
	/// to leave an instance asleep for the next orchestrator over the folder.
	/// </summary>
	public void ShutDownWhen(Func<Guid, WorkflowStatus, int, bool> condition) {
		var hasMet = 0;
		Orchestrator.WorkflowChanged += (id, status, step) => {
			if (condition(id, status, step) && Interlocked.Exchange(ref hasMet, 1) == 0)
				Orchestrator.NotifyShutdown();
		};
	}

	/// <summary>
	/// Holds the orchestrator's announcement of the first unit of work that meets the condition until the hold is disposed. The instance's
	/// next step waits for the announcement, so a test does what it wants to do while the instance sleeps without racing the instance's
	/// wake time. The hold lets go by itself after thirty seconds, so a test that fails does not keep its run from ending.
	/// </summary>
	public StepHold HoldWhen(Func<Guid, WorkflowStatus, int, bool> condition) {
		var hold = new StepHold();
		Orchestrator.WorkflowChanged += (id, status, step) => {
			if (condition(id, status, step))
				hold.Hold(id);
		};
		return hold;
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

	/// <summary>An announcement that <see cref="HoldWhen"/> holds. Disposing it lets the announcement end.</summary>
	internal sealed class StepHold : IDisposable {
		private readonly TaskCompletionSource<Guid> _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
		private readonly ManualResetEventSlim _released = new();
		private int _hasMet;

		/// <summary>Completes with the instance's ID once its announcement is held. A wait of more than thirty seconds fails the test.</summary>
		public Task<Guid> Reached => _reached.Task.WaitAsync(TimeSpan.FromSeconds(30));

		/// <summary>Lets the held announcement end, so the instance runs on. An announcement that comes later is not held.</summary>
		public void Dispose()
			=> _released.Set();

		// Holds the first announcement that meets the condition, on the thread that announces it, until the hold is disposed
		internal void Hold(Guid id) {
			if (Interlocked.Exchange(ref _hasMet, 1) != 0)
				return;
			_reached.TrySetResult(id);
			_released.Wait(TimeSpan.FromSeconds(30));
		}
	}

	#endregion
}
