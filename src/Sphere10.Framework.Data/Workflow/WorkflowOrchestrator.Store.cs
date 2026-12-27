// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Threading.Tasks;

namespace Sphere10.Framework.Data.Workflow;

// The orchestrator's file store: how the files of the instances are created, read and deleted, how the jobs of sleeping instances get into the
// stored schedule and out of it, and the copy of instances from another store.
public sealed partial class WorkflowOrchestrator {

	/// <summary>
	/// Copies every instance of another orchestrator's store into this one's, for a state class whose members have changed. Neither
	/// orchestrator may be running.
	/// </summary>
	/// <remarks>
	/// <paramref name="previous"/> is an orchestrator over the old folder, with the workflows and state classes the instances were written
	/// with. This orchestrator is over a new folder. An instance keeps its ID, position, status, times and history, so a handle to it stays
	/// valid. It lands with the workflow of the same name whose state class takes its state. An instance whose workflow has other steps here
	/// is suspended when it is next due, as on any start. A copy that was interrupted is called again and leaves out what is already there.
	/// </remarks>
	/// <param name="convertState">
	/// Gives the state an instance continues with from the state it had, for a state class that changed. Null keeps every state object.
	/// </param>
	/// <returns>How many instances were copied.</returns>
	public int ImportFrom(WorkflowOrchestrator previous, Func<object, object> convertState = null) {
		// The files are copied one by one on this thread
		Guard.ArgumentNotNull(previous, nameof(previous));
		Guard.Ensure(_phase == Phase.Created && previous._phase == Phase.Created, "Instances are copied before either orchestrator runs");
		var copied = 0;
		foreach (var id in previous._files.FileKeys.ToArray()) {
			// A file without a record is what an interrupted start or copy left behind
			var record = previous.ReadRecord(id);
			if (record == null)
				continue;
			if (_files.ContainsFile(id)) {
				if (ReadRecord(id) != null)
					continue;
				DeleteFile(id);
			}

			// Read the instance with the workflow it was written with
			var former = previous.Track(record).Definition;
			if (former == null)
				throw new InvalidOperationException(previous.DescribeMismatch(record) + " It cannot be copied.");
			using (var space = former.OpenFile(previous._files.GetFilePath(id), previous.MaxMemory))
				record = former.Read(space);

			// Write it with the workflow that continues it
			var state = convertState != null ? convertState(record.State) : record.State;
			var definition = _definitions.FirstOrDefault(candidate => candidate.Name == record.WorkflowName && candidate.StateType.IsInstanceOfType(state));
			Guard.Ensure(
				definition != null,
				$"No workflow '{record.WorkflowName}' with a state of type {state?.GetType().Name ?? "null"} was added to take workflow instance {id}"
			);
			CreateFile(definition, definition.Import(record, state));
			copied++;
		}
		return copied;
	}

	// Makes what the orchestrator keeps in memory of a stored instance, with the workflow the instance belongs to.
	private StoredInstance Track(IWorkflowInstance record) {
		var instance = new StoredInstance { ID = record.ID, Status = record.Status, Step = record.Step, DueTime = record.DueTime };
		Identify(instance, record);
		return instance;
	}

	// Matches an instance with its workflow, unless that was done. The caller holds the instance.
	private void Identify(StoredInstance instance, IWorkflowInstance record = null) {
		// A workflow whose state class has other members than the instance was written with cannot read its state. A file written before the
		// library moved into Sphere10.Framework.Data names the library's classes in their former namespace, which is read as the current one.
		if (instance.IsIdentified)
			return;
		record ??= ReadRecord(instance.ID);
		var layout = WorkflowLayout.Read(record.Layout);
		instance.Definition = _definitions.FirstOrDefault(
			candidate => candidate.Name == record.WorkflowName && candidate.Version == record.WorkflowVersion && candidate.Layout == layout
		);
		instance.CanRun = instance.Definition?.StepFingerprint == record.StepFingerprint;
		instance.IsIdentified = true;
	}

	// Takes the job of a sleeping instance out of the stored schedule and waits until that is stored, so that no job says when an instance is
	// due while its file may be about to say something else. The caller holds the instance.
	private async Task TakeJobAsync(StoredInstance instance) {
		// An instance that is due or suspended has none
		if (!instance.HasJob)
			return;
		var change = new JobChange { InstanceID = instance.ID, Outcome = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously) };
		using (_lock.EnterWriteScope()) {
			_jobChanges.Add(change);
			_signal.Set();
		}
		var failure = await change.Outcome.Task.ConfigureAwait(false);
		if (failure != null)
			throw new InvalidOperationException($"The job of workflow instance {instance.ID} could not be taken out of the stored schedule", failure);
		instance.HasJob = false;
	}

	// Gives a sleeping instance a job in the stored schedule, which is stored a moment later. When that fails, or the process stops first, the
	// next start finds no job and reads the instance's file. The caller holds the instance or is the only one that knows it.
	private void PutJob(StoredInstance instance) {
		if (instance.HasJob || instance.HasEnded || instance.Status != WorkflowStatus.Active || instance.DueTime <= DateTime.UtcNow)
			return;
		instance.HasJob = true;
		using (_lock.EnterWriteScope()) {
			_jobChanges.Add(new JobChange { InstanceID = instance.ID, Step = instance.Step, DueTime = instance.DueTime });
			_signal.Set();
		}
	}

	// Reads the record of an instance without its state. It gives null for a file in which no instance was ever committed.
	private IWorkflowInstance ReadRecord(Guid id) {
		using var space = WorkflowInstanceFile.Open<UnreadState>(_files.GetFilePath(id), MaxMemory);
		return space.GetAll<WorkflowInstance<UnreadState>>().SingleOrDefault();
	}

	// Describes an instance as it is stored, or gives null when it has ended. A unit of work has the file for as long as it lasts, and what
	// the file said before is at hand then.
	private async Task<WorkflowInstanceInfo> ReadInfoAsync(StoredInstance instance) {
		while (true) {
			// The head of the instance's line says what it read when it is a unit of work. Whoever has it for something else is waited for.
			Holding holding;
			Task<ActionScope<AsyncSynchronizedGate>> turn = null;
			using (instance.EnterWriteScope()) {
				if (instance.HasEnded)
					return null;
				holding = instance.Holding;
				if (holding == null)
					turn = JoinLine(instance);
			}
			if (holding != null) {
				var description = await holding.Description.Task.ConfigureAwait(false);
				if (description != null)
					return description;
				continue;
			}

			// Nobody was in the line, so the caller's turn has come and the file is read
			if (!await TakeTurnAsync(instance, turn).ConfigureAwait(false))
				return null;
			try {
				var record = ReadRecord(instance.ID);
				Identify(instance, record);
				return Describe(record, instance.Definition);
			} finally {
				Release(instance);
			}
		}
	}

	// Writes the file of a new instance and commits it. What a failure leaves of the file is the caller's to delete.
	private void CreateFile(WorkflowDefinitionBase definition, IWorkflowInstance record) {
		// The store creates and deletes its folders with its files, so these are done one at a time
		string path;
		using (_fileStoreLock.EnterWriteScope())
			path = _files.RegisterFile(record.ID);
		using var space = definition.OpenFile(path, MaxMemory);
		definition.Add(space, record);
		space.Commit();
	}

	// Deletes the file of an instance, when there is one. It is closed, and its folder in the store goes with the last file in it.
	private void DeleteFile(Guid id) {
		using (_fileStoreLock.EnterWriteScope())
			if (_files.ContainsFile(id))
				_files.Delete(id);
	}

	// Says why a stored instance does not fit the workflows that were added.
	private string DescribeMismatch(IWorkflowInstance record) {
		// The workflow may be missing, or it may be there with other classes or other steps
		var subject = $"Workflow instance {record.ID} was started on '{record.WorkflowName}' version {record.WorkflowVersion}";
		var definition = _definitions.FirstOrDefault(candidate => candidate.Name == record.WorkflowName && candidate.Version == record.WorkflowVersion);
		if (definition == null)
			return subject + ", which was not added to the orchestrator.";
		var layout = WorkflowLayout.Read(record.Layout);
		if (definition.Layout == layout)
			return subject + " with other steps than the orchestrator has.";
		var written = layout.Split('\n');
		var wanted = definition.Layout.Split('\n');
		return subject + " with other stored members than the orchestrator has, and ImportFrom copies it to a new folder. " +
			$"Only in the file: {string.Join(" | ", written.Except(wanted))}. Only in the orchestrator: {string.Join(" | ", wanted.Except(written))}.";
	}

	// Copies what an instance's record says into an object that can leave the orchestrator.
	private static WorkflowInstanceInfo Describe(IWorkflowInstance record, WorkflowDefinitionBase definition)
		=> new() {
			ID = record.ID,
			WorkflowName = record.WorkflowName,
			WorkflowVersion = record.WorkflowVersion,
			Step = record.Step,
			StepName = definition?.GetStepName(record.Step),
			Status = record.Status,
			Attempt = record.Attempt,
			StartTrigger = record.StartTrigger,
			StartedOn = record.StartedOn,
			UpdatedOn = record.UpdatedOn,
			DueTime = record.DueTime,
			History = (record.History ?? Array.Empty<WorkflowHistoryRecord>())
				.Select(entry => new WorkflowHistoryRecord { Time = entry.Time, Kind = entry.Kind, Step = entry.Step, Name = entry.Name, Detail = entry.Detail })
				.ToArray()
		};
}
