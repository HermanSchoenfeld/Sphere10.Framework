// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Data;

namespace Sphere10.Framework.Workflow;

/// <summary>
/// Runs workflows. Every instance is an Object Space file of its own in a file store, named by the instance's ID, and the schedule of the
/// sleeping ones is an Object Space beside them. The orchestrator executes each instance's steps as they fall due and gives every start, step
/// and trigger a transaction of its own, so a process that stops at any moment loses at most the units of work in progress.
/// </summary>
/// <remarks>
/// <para>
/// Add the workflows, call <see cref="RunAsync"/> once and call <see cref="NotifyShutdown"/> when the host stops. Several instances run side
/// by side, up to <see cref="MaxConcurrentInstances"/>, and the units of work of one instance run one after the other. A call waits for the
/// instance it is about and for no other, and a start waits for nothing.
/// </para>
/// <para>
/// The orchestrator is a loop that awaits the next due time and has no thread of its own. A step runs on the thread pool without a
/// synchronization context, and occupies no thread while it awaits. A step may start other workflows with <c>StartWorkflow</c>, from whatever
/// thread its work is on by then. The new instances come into being when the step commits and are dropped when it fails. Every other call
/// could wait for a unit of work, so it is refused from a step with an exception.
/// </para>
/// <para>
/// The methods of a workflow serve every instance of it, so what they share outside the state has to be safe to use from several threads.
/// </para>
/// </remarks>
public sealed partial class WorkflowOrchestrator {

	/// <summary>
	/// Raised after each committed unit of work on an instance, with the instance's ID and the status and step the unit left it at.
	/// <see cref="WorkflowStatus.Completed"/> and <see cref="WorkflowStatus.Terminated"/> say that the instance was deleted. A new instance
	/// is announced at step 0, before its first unit of work.
	/// </summary>
	/// <remarks>
	/// The event is raised where the work was done, so handlers run side by side for different instances. The instance's next step waits until
	/// its handlers have returned. A handler may call any member of the orchestrator.
	/// </remarks>
	public event EventHandlerEx<Guid, WorkflowStatus, int> WorkflowChanged;

	private readonly GuidFileStore _files;
	private readonly List<WorkflowDefinitionBase> _definitions;
	private readonly SynchronizedDictionary<Guid, StoredInstance> _instances;
	private readonly SortedSet<StoredInstance> _schedule;
	private readonly AsyncLocal<UnitOfWork> _currentUnit;
	private readonly TaskCompletionSource<WorkflowStartupReport> _started;
	private readonly List<JobChange> _jobChanges;
	private readonly AsyncAutoResetEvent _signal;
	private readonly SynchronizedObject _lock;
	private readonly SynchronizedObject _fileStoreLock;
	private volatile Phase _phase;
	private bool _hasRun;
	private int _running;
	private int _calls;
	private Exception _failure;

	/// <summary>Creates an orchestrator that keeps its instances in the given file store, one file per instance.</summary>
	/// <param name="fileStore">
	/// The store whose folder holds the instances, with the orchestrator's schedule beside them in <c>scheduler.db</c>, and nothing else. The
	/// caller owns it and disposes it after the orchestrator has stopped.
	/// </param>
	public WorkflowOrchestrator(GuidFileStore fileStore) {
		Guard.ArgumentNotNull(fileStore, nameof(fileStore));
		_files = fileStore;
		_definitions = new List<WorkflowDefinitionBase>();
		_instances = new SynchronizedDictionary<Guid, StoredInstance>();
		_schedule = new SortedSet<StoredInstance>(Comparer<StoredInstance>.Create(
			(left, right) => (left.ScheduledFor.Value, left.ID).CompareTo((right.ScheduledFor.Value, right.ID))
		));
		_currentUnit = new AsyncLocal<UnitOfWork>();
		_started = new TaskCompletionSource<WorkflowStartupReport>(TaskCreationOptions.RunContinuationsAsynchronously);
		_jobChanges = new List<JobChange>();
		_signal = new AsyncAutoResetEvent();
		_lock = new SynchronizedObject();
		_fileStoreLock = new SynchronizedObject();
		Logger = new NoOpLogger();
		MaxConcurrentInstances = Math.Max(Environment.ProcessorCount, 4);
	}

	/// <summary>
	/// Where the orchestrator reports its start, failed steps, suspended instances and defects, from any thread. The default logs nothing.
	/// </summary>
	public ILogger Logger { get; set; }

	/// <summary>
	/// How many instances run their steps at the same time, those that await included. It is read when the orchestrator begins to run. The
	/// default is the number of processors and at least four.
	/// </summary>
	public int MaxConcurrentInstances {
		get;
		set {
			Guard.ArgumentGT(value, 0, nameof(value));
			field = value;
		}
	}

	/// <summary>
	/// The budget in bytes of the page cache of one open instance, which the Object Space builder's <c>WithMaxMemory</c> receives. Null
	/// leaves the builder's own setting. Only an instance that is being worked on or read is open.
	/// </summary>
	public long? MaxMemory { get; set; }

	/// <summary>The workflows that were added, in the order they were added.</summary>
	public WorkflowDefinitionBase[] Workflows => _definitions.ToArray();

	/// <summary>What the orchestrator found in its file store when it began to run. It is null until then.</summary>
	public WorkflowStartupReport StartupReport { get; private set; }

	/// <summary>
	/// Completes with <see cref="StartupReport"/> once the orchestrator has put its instances on the schedule, and fails when it cannot run
	/// over the file store. A host awaits it after <see cref="RunAsync"/>, so that the failure stops the host's own start.
	/// </summary>
	public Task<WorkflowStartupReport> Started => _started.Task;

	/// <summary>
	/// Adds a workflow, before <see cref="RunAsync"/>. Several versions of one workflow can be added, and each instance runs on the version
	/// it was started on.
	/// </summary>
	public void AddWorkflow(WorkflowDefinitionBase definition) {
		Guard.ArgumentNotNull(definition, nameof(definition));
		Guard.Ensure(_phase == Phase.Created, "Workflows are added before the orchestrator runs, because each stored instance is matched with its workflow at the start");
		Guard.Argument(
			!_definitions.Any(candidate => candidate.Name == definition.Name && candidate.Version == definition.Version),
			nameof(definition),
			$"Workflow '{definition.Name}' version {definition.Version} was already added"
		);
		_definitions.Add(definition);
	}

	/// <summary>
	/// Asks the orchestrator to stop. The units of work in progress commit, nothing new begins, and the task of <see cref="RunAsync"/> then
	/// completes. The call itself does not wait.
	/// </summary>
	public void NotifyShutdown() {
		using (_lock.EnterWriteScope()) {
			_phase = Phase.Stopping;
			_signal.Set();
		}
	}

	/// <summary>
	/// Starts an instance of the workflow whose <c>OnTrigger</c> blocks use the trigger's enum type. The trigger is recorded as what started
	/// the instance and selects nothing else. Every instance begins at the first step of <c>Main</c>, which runs in the instance's first
	/// unit of work, after this call.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The call writes the new instance's file and returns. It waits for no other instance, and the orchestrator need not be running. An
	/// instance that is started on an orchestrator that does not run is stored, and the next orchestrator that runs over the folder runs it.
	/// </para>
	/// <para>
	/// A start made by a step or a trigger block joins that unit of work, on whatever thread the work is by then. The new instance comes into
	/// being when the unit commits and is dropped when the unit fails, so its ID names nothing until then.
	/// </para>
	/// </remarks>
	/// <param name="state">The new instance's state, of the workflow's state class.</param>
	/// <param name="id">The new instance's ID.</param>
	/// <returns>A handle to the new instance. A call from outside a unit of work returns after the commit.</returns>
	public WorkflowHandle StartWorkflow(Enum trigger, object state, out Guid id) {
		// The trigger's enum type names one workflow. Of several versions the latest starts.
		Guard.ArgumentNotNull(trigger, nameof(trigger));
		var candidates = _definitions.Where(candidate => candidate.Triggers.Any(known => known.GetType() == trigger.GetType())).ToArray();
		Guard.Argument(candidates.Length > 0, nameof(trigger), $"No workflow has an OnTrigger block for a trigger of type {trigger.GetType().Name}");
		Guard.Argument(
			candidates.Select(candidate => candidate.Name).Distinct().Count() == 1,
			nameof(trigger),
			$"Several workflows have OnTrigger blocks for triggers of type {trigger.GetType().Name}, so the workflow is started by its name"
		);
		id = Start(candidates.MaxBy(candidate => candidate.Version), state, trigger);
		return new WorkflowHandle(this, id);
	}

	/// <summary>
	/// Starts an instance of the workflow with the given name. Of several versions the latest starts. The other overload describes when the
	/// new instance is stored and who runs it.
	/// </summary>
	/// <param name="state">The new instance's state, of the workflow's state class.</param>
	/// <param name="id">The new instance's ID.</param>
	/// <returns>A handle to the new instance. A call from outside a unit of work returns after the commit.</returns>
	public WorkflowHandle StartWorkflow(string name, object state, out Guid id) {
		Guard.ArgumentNotNullOrWhitespace(name, nameof(name));
		var candidates = _definitions.Where(candidate => candidate.Name == name).ToArray();
		Guard.Argument(candidates.Length > 0, nameof(name), $"No workflow is called '{name}'");
		id = Start(candidates.MaxBy(candidate => candidate.Version), state, null);
		return new WorkflowHandle(this, id);
	}

	/// <summary>
	/// Fires a trigger at an instance and completes after the commit. The workflow's <c>OnTrigger</c> block runs to its end in one
	/// transaction, on the thread pool and without what the caller's flow carries. A block that throws is rolled back as a whole, and its
	/// exception is thrown here. The call waits for the instance's step in progress, when there is one.
	/// </summary>
	/// <returns>False when there is no such instance, it is not active or nothing accepts the trigger at the step it is at.</returns>
	public async Task<bool> FireTriggerAsync(Guid id, Enum trigger) {
		Guard.ArgumentNotNull(trigger, nameof(trigger));
		await BeginCallAsync().ConfigureAwait(false);
		try {
			// A trigger happens to an active instance
			if (!_instances.TryGetValue(id, out var instance) || !await HoldAsync(instance).ConfigureAwait(false))
				return false;
			var changes = new List<Change>();
			var isAccepted = false;
			try {
				if (instance.Status != WorkflowStatus.Active)
					return false;
				Identify(instance);

				// The block is the workflow's code, so it runs where the steps run
				if (instance.CanRun) {
					await RunDetached(async () => isAccepted = await PerformAsync(
						instance,
						(record, now) => instance.Definition.FireTriggerAsync(record, trigger, now),
						changes
					)).ConfigureAwait(false);
				} else
					await SuspendAsync(instance, changes).ConfigureAwait(false);
			} finally {
				Release(instance);
			}
			Announce(changes);
			return isAccepted;
		} finally {
			EndCall();
		}
	}

	/// <summary>Gives a handle to the instance with the given ID. It loads nothing and does not tell whether the instance exists.</summary>
	public WorkflowHandle GetWorkflow(Guid id)
		=> new(this, id);

	/// <summary>
	/// Puts a suspended instance back on the schedule, due at once at the step it failed at. An instance whose workflow was not added, or
	/// whose workflow has other steps or another state than those the instance was started on, is refused and stays suspended.
	/// </summary>
	public async Task ResumeWorkflowAsync(Guid id) {
		await BeginCallAsync().ConfigureAwait(false);
		try {
			Guard.Ensure(_instances.TryGetValue(id, out var instance) && await HoldAsync(instance).ConfigureAwait(false), $"There is no workflow instance {id}");
			var changes = new List<Change>();
			try {
				Identify(instance);
				if (!instance.CanRun)
					throw new InvalidOperationException(DescribeMismatch(ReadRecord(id)) + " It cannot be resumed.");
				await PerformAsync(
					instance,
					(record, now) => {
						instance.Definition.Resume(record, now);
						return Task.FromResult(true);
					},
					changes
				).ConfigureAwait(false);
			} finally {
				Release(instance);
			}
			Announce(changes);
		} finally {
			EndCall();
		}
	}

	/// <summary>Deletes an instance, whatever its status and whether or not its workflow was added. The call waits for its step in progress.</summary>
	/// <returns>False when there is no such instance, which includes one that has already completed.</returns>
	public async Task<bool> TerminateWorkflowAsync(Guid id) {
		await BeginCallAsync().ConfigureAwait(false);
		try {
			// The file is the instance, so deleting it is the whole unit of work
			if (!_instances.TryGetValue(id, out var instance) || !await HoldAsync(instance).ConfigureAwait(false))
				return false;
			var changes = new List<Change>();
			try {
				await TakeJobAsync(instance).ConfigureAwait(false);
				DeleteFile(id);
				Forget(instance);
				Note(changes, instance, WorkflowStatus.Terminated, instance.Step);
			} finally {
				Release(instance);
			}
			Announce(changes);
			return true;
		} finally {
			EndCall();
		}
	}

	/// <summary>
	/// Describes the instance with the given ID as it is stored now, or gives null when there is none. An instance whose step is in progress
	/// is described as it was before the step, so the call never waits for a step.
	/// </summary>
	public async Task<WorkflowInstanceInfo> GetWorkflowInfoAsync(Guid id) {
		await BeginCallAsync().ConfigureAwait(false);
		try {
			return _instances.TryGetValue(id, out var instance) ? await ReadInfoAsync(instance).ConfigureAwait(false) : null;
		} finally {
			EndCall();
		}
	}

	/// <summary>
	/// Describes every stored instance that has the given status, oldest first. The file of each is opened, several at a time, and as with
	/// <see cref="GetWorkflowInfoAsync"/> no step is waited for. An instance whose file cannot be read is logged and left out.
	/// </summary>
	public async Task<WorkflowInstanceInfo[]> GetWorkflowsAsync(WorkflowStatus status) {
		await BeginCallAsync().ConfigureAwait(false);
		try {
			// The status of every instance is in memory. One that changes meanwhile is left out by what its file says.
			var found = new SynchronizedList<WorkflowInstanceInfo>();
			await Parallel.ForEachAsync(
				SnapshotInstances().Where(instance => instance.Status == status),
				new ParallelOptions { MaxDegreeOfParallelism = MaxConcurrentInstances },
				async (instance, _) => {
					try {
						var info = await ReadInfoAsync(instance);
						if (info?.Status == status)
							found.Add(info);
					} catch (Exception error) {
						Logger.Exception(error, $"The file of workflow instance {instance.ID} could not be read, so the instance is missing from a list");
					}
				}
			).ConfigureAwait(false);
			return found.OrderBy(info => info.StartedOn).ToArray();
		} finally {
			EndCall();
		}
	}

	/// <summary>
	/// Reads from an instance's state and returns what the reader made of it. The state object is a fresh copy from the instance's file, and
	/// what the reader changes in it is not stored. The call waits for the instance's step in progress, when there is one.
	/// </summary>
	/// <typeparam name="TState">The class of the instance's state.</typeparam>
	/// <typeparam name="TResult">What the reader returns.</typeparam>
	public async Task<TResult> ReadStateAsync<TState, TResult>(Guid id, Func<TState, TResult> reader)
		where TState : class {
		Guard.ArgumentNotNull(reader, nameof(reader));
		await BeginCallAsync().ConfigureAwait(false);
		try {
			Guard.Ensure(_instances.TryGetValue(id, out var instance) && await HoldAsync(instance).ConfigureAwait(false), $"There is no workflow instance {id}");
			TState state;
			try {
				Identify(instance);
				if (instance.Definition == null)
					throw new InvalidOperationException(DescribeMismatch(ReadRecord(id)) + " Its state cannot be read.");
				using var space = instance.Definition.OpenFile(_files.GetFilePath(id), MaxMemory);
				state = (TState)instance.Definition.Read(space).State;
			} finally {
				Release(instance);
			}

			// The reader has the copy to itself, so it may take its time or call the orchestrator
			return reader(state);
		} finally {
			EndCall();
		}
	}

	#region Inner Types

	/// <summary>Where the orchestrator is in its own life.</summary>
	private enum Phase {

		/// <summary>It has not been run. Instances can be started and nothing runs them.</summary>
		Created,

		/// <summary>It reads the schedule and the instances that are not on it. Calls wait until it has.</summary>
		Starting,

		/// <summary>It runs instances and serves calls.</summary>
		Running,

		/// <summary>It was asked to stop, failed to start or has stopped.</summary>
		Stopping
	}

	/// <summary>
	/// What the orchestrator keeps in memory of one stored instance: what the schedule needs, and who has the instance's file open. Its own scopes
	/// guard who has it and whether it has ended.
	/// </summary>
	private sealed class StoredInstance : SynchronizedObject {

		/// <summary>The instance's identity, which names its file.</summary>
		public Guid ID { get; init; }

		/// <summary>
		/// Whether the instance was matched with its workflow. One that was asleep at the start is matched when its file is first opened.
		/// </summary>
		public bool IsIdentified { get; set; }

		/// <summary>The workflow the instance was started on, or null when it was not added or stores its instances in another layout.</summary>
		public WorkflowDefinitionBase Definition { get; set; }

		/// <summary>Whether the workflow still has the steps the instance was started on.</summary>
		public bool CanRun { get; set; }

		/// <summary>The status the file says.</summary>
		public WorkflowStatus Status { get; set; }

		/// <summary>The step the file says.</summary>
		public int Step { get; set; }

		/// <summary>The time the file says the instance is due. It is null for an instance that is not active.</summary>
		public DateTime? DueTime { get; set; }

		/// <summary>The time the instance has on the schedule in memory, or null when it is not on it.</summary>
		public DateTime? ScheduledFor { get; set; }

		/// <summary>Whether the stored schedule has a job for the instance or was asked to take one. Whoever holds the instance changes it.</summary>
		public bool HasJob { get; set; }

		/// <summary>How often in a row the instance's file could not be opened when the instance was due.</summary>
		public int FailedOpens { get; set; }

		/// <summary>Whether the instance was started by the call in progress, which announces it first and schedules it then.</summary>
		public bool IsNew { get; set; }

		/// <summary>How many committed units of work of the instance the handlers are still to hear of, or are hearing of.</summary>
		public int Announcements { get; set; }

		/// <summary>Admits one unit of work or call at a time to the instance and its file, in the order they asked.</summary>
		public AsyncSynchronizedGate Gate { get; } = new();

		/// <summary>How many units of work and calls have the instance or wait for it.</summary>
		public int InLine { get; set; }

		/// <summary>The head of the line, which has the instance or is admitted next, or null when nobody is in the line.</summary>
		public Holding Holding { get; set; }

		/// <summary>Whether the instance has ended. One whose file cannot be read after a failed commit counts as ended until the next start.</summary>
		public bool HasEnded { get; set; }
	}

	/// <summary>
	/// The head of an instance's line: the unit of work or call that has the instance, or the one that the gate admits next. It may await while
	/// it has the instance.
	/// </summary>
	private sealed class Holding {

		/// <summary>The admission, whose disposal lets the next in line in. It is the default until the gate has admitted the head.</summary>
		public ActionScope<AsyncSynchronizedGate> Admission { get; set; }

		/// <summary>
		/// What the file said before the unit of work, as soon as the unit has read it. A holder that reads the file for no unit of work gives
		/// null when it lets go.
		/// </summary>
		public TaskCompletionSource<WorkflowInstanceInfo> Description { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
	}

	/// <summary>
	/// A unit of work while its step or trigger block runs, which collects the starts it asks for. Its write scope guards the starts and whether
	/// it is open, because a step's work can be on any thread.
	/// </summary>
	private sealed class UnitOfWork : SynchronizedObject {

		/// <summary>The starts that join the unit.</summary>
		public List<PendingStart> Starts { get; } = new();

		/// <summary>Whether the unit still takes starts, which it does until its step has ended.</summary>
		public bool IsOpen { get; set; } = true;
	}

	/// <summary>A start that a step or a trigger block asked for. It becomes an instance when its unit of work commits.</summary>
	/// <param name="Definition">The workflow to start.</param>
	/// <param name="State">The new instance's state.</param>
	/// <param name="Trigger">The trigger the instance is started with, or null.</param>
	/// <param name="ID">The ID the caller was given for the new instance.</param>
	private sealed record PendingStart(WorkflowDefinitionBase Definition, object State, Enum Trigger, Guid ID);

	/// <summary>A change of the stored schedule, which the orchestrator's loop makes for the units of work and the calls.</summary>
	private sealed class JobChange {

		/// <summary>The instance whose job changes.</summary>
		public Guid InstanceID { get; init; }

		/// <summary>The step the instance sleeps at.</summary>
		public int Step { get; init; }

		/// <summary>When the instance is due, or null to take its job out.</summary>
		public DateTime? DueTime { get; init; }

		/// <summary>Gets null when the change was stored, or why it was not. It is null itself when nobody waits for the change.</summary>
		public TaskCompletionSource<Exception> Outcome { get; init; }
	}

	/// <summary>What a committed unit of work did to one instance, which is announced and brings the schedule up to date.</summary>
	/// <param name="Instance">The instance.</param>
	/// <param name="Status">The status the unit left it with.</param>
	/// <param name="Step">The step the unit left it at.</param>
	private sealed record Change(StoredInstance Instance, WorkflowStatus Status, int Step);

	#endregion
}
