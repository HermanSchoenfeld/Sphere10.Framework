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

namespace Sphere10.Framework.Data.Workflow;

// The work: the loop that runs the instances, the units of work with their commit and rollback, and the schedule in memory. The orchestrator
// has no thread of its own. What has to wait awaits, so an orchestrator whose instances all sleep is one timer. The lock guards the phase, the
// counts of what is in progress, the schedule in memory and the changes the stored schedule is to get. It is taken for a moment and never while
// a file is worked on. An instance is held by one unit of work or call at a time, which may await while it holds it.
public sealed partial class WorkflowOrchestrator {

	/// <summary>How often the wait for a file that cannot be opened doubles, which makes the longest wait about three quarters of an hour.</summary>
	private const int MaxOpenRetryDoublings = 8;

	/// <summary>How long an instance whose file could not be opened waits for the next attempt. Each further attempt waits twice as long.</summary>
	private static readonly TimeSpan OpenRetryInterval = TimeSpan.FromSeconds(10);

	/// <summary>The longest the loop waits before it looks at the clock again, so that a clock that was set is noticed.</summary>
	private static readonly TimeSpan LongestWait = TimeSpan.FromHours(1);

	/// <summary>
	/// Claims the file store, reads the stored schedule and the instances that are not on it, and from then on runs the instances as they fall
	/// due.
	/// </summary>
	/// <param name="cancel">Cancelling it is the same as calling <see cref="NotifyShutdown"/>.</param>
	/// <returns>
	/// A task that completes after cancellation or <see cref="NotifyShutdown"/>, when the last unit of work has ended and every file is
	/// closed. It fails when another orchestrator already runs over the same folder.
	/// </returns>
	public async Task RunAsync(CancellationToken cancel = default) {
		// An orchestrator runs once
		using (_lock.EnterWriteScope()) {
			Guard.Ensure(!_hasRun, "The orchestrator has already been run");
			Guard.Ensure(_definitions.Count > 0, "The orchestrator has no workflows to run");
			_hasRun = true;
			if (_phase == Phase.Created)
				_phase = Phase.Starting;
		}

		// The caller has its task from here on. Nothing below holds up its thread or comes back to it, so a user interface can run one too.
		await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
		using var registration = cancel.Register(NotifyShutdown);
		FileStream claim = null;
		WorkflowSchedule schedule = null;
		try {
			// Files are open only for as long as they are worked on, so they would not keep a second orchestrator from running the same
			// instances. The claim does. It is a file in the store's own folder, where the store itself keeps only folders.
			var folder = Directory.CreateDirectory(_files.BaseDirectory).FullName;
			try {
				claim = new FileStream(Path.Combine(folder, "orchestrator.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
			} catch (IOException error) {
				throw new InvalidOperationException($"Another workflow orchestrator already runs over the folder '{folder}'", error);
			}

			// Open the stored schedule. What it says follows from the instances, so one that cannot be read is made again.
			schedule = new WorkflowSchedule(Path.Combine(folder, "scheduler.db"));
			try {
				schedule.Open();
			} catch (Exception error) {
				Logger.Exception(error, "The stored schedule could not be read. It is made again from the files of the instances.");
				schedule.Recreate();
			}

			// An instance with a job sleeps until the time the job says, and its file is not opened before then. A job whose instance is
			// gone is dropped.
			Guid[] ids;
			using (_fileStoreLock.EnterWriteScope())
				ids = _files.FileKeys.ToArray();
			var stored = ids.ToHashSet();
			foreach (var job in schedule.Jobs.ToArray()) {
				if (stored.Contains(job.InstanceID)) {
					_instances[job.InstanceID] = new StoredInstance {
						ID = job.InstanceID,
						Status = WorkflowStatus.Active,
						Step = job.Step,
						DueTime = job.DueTime,
						HasJob = true
					};
				} else
					_jobChanges.Add(new JobChange { InstanceID = job.InstanceID });
			}

			// Read the record of every other instance, several at a time. It was due or suspended, is new, or was worked on when the process
			// stopped. Each file is closed again before the next is opened, so memory does not grow with their number.
			var unreadable = new SynchronizedList<Guid>();
			var unitsOfWork = new SynchronizedDictionary<Guid, int>();
			var undecided = new SynchronizedList<IWorkflowInstance>();
			var limit = MaxConcurrentInstances;
			await Parallel.ForEachAsync(ids, new ParallelOptions { MaxDegreeOfParallelism = limit }, (id, _) => {
				// One with a job is already known, and so is one that was started on this orchestrator, whose file may not be complete yet
				if (_instances.ContainsKey(id))
					return ValueTask.CompletedTask;
				try {
					// A file without a record belongs to a start that never committed, so nobody was given its ID. A file of an instance
					// that has ended was to be deleted.
					var record = ReadRecord(id);
					if (record != null)
						unitsOfWork[id] = record.UnitsOfWork;
					if (record == null || record.Status is WorkflowStatus.Completed or WorkflowStatus.Terminated) {
						DeleteFile(id);
						return ValueTask.CompletedTask;
					}

					// Whether an instance that a step started, and that has not run, came into being depends on the instance of that step
					if (record.StartedBy != null && record.UnitsOfWork == 0)
						undecided.Add(record);
					else
						_instances[id] = Track(record);
				} catch (Exception error) {
					unreadable.Add(id);
					Logger.Exception(error, $"The file of workflow instance {id} could not be read. The instance does not run until a later start has read it.");
				}
				return ValueTask.CompletedTask;
			});

			// The unit of work that started an instance counts once its own instance has committed it. An instance that is gone has
			// ended, and it was deleted only after its last unit of work had committed. One that has a job was not being worked on, so none
			// of its units is open.
			foreach (var record in undecided) {
				var starter = record.StartedBy.Value;
				if (unreadable.Contains(starter)) {
					unreadable.Add(record.ID);
					Logger.Error($"Workflow instance {record.ID} does not run until a later start has read the file of instance {starter}, which started it");
				} else if (unitsOfWork.TryGetValue(starter, out var committed) && committed < record.StartedInUnit) {
					DeleteFile(record.ID);
					Logger.Info($"Workflow instance {record.ID} was deleted, because the unit of work of instance {starter} that started it never committed");
				} else
					_instances[record.ID] = Track(record);
			}

			// The instances that sleep without a job get one
			foreach (var instance in SnapshotInstances())
				PutJob(instance);

			// Put the instances on the schedule in memory. One that is being started at this moment is scheduled by its own start. A shutdown
			// that was asked for meanwhile keeps anything from running.
			var instances = SnapshotInstances();
			using (_lock.EnterWriteScope()) {
				StartupReport = new WorkflowStartupReport {
					ActiveInstances = instances.Count(instance => instance.Status == WorkflowStatus.Active),
					SuspendedInstances = instances.Count(instance => instance.Status == WorkflowStatus.Suspended),
					UnreadableInstances = unreadable.ToArray()
				};
				if (_phase == Phase.Starting)
					_phase = Phase.Running;
				foreach (var instance in instances.Where(instance => !instance.IsNew))
					Schedule(instance);
			}
			Logger.Info($"Workflow orchestrator started with {StartupReport.ActiveInstances} active and {StartupReport.SuspendedInstances} suspended instances");
			if (StartupReport.SuspendedInstances > 0)
				Logger.Warning($"{StartupReport.SuspendedInstances} suspended workflow instances wait for ResumeWorkflowAsync or TerminateWorkflowAsync");
			_started.SetResult(StartupReport);

			// Run what is due, store what changed in the schedule, and await the next due time or a change, until the orchestrator was asked to
			// stop and nothing is in progress
			while (true) {
				// Take the instances that are due, as many as may run beside those that do, and the changes of the stored schedule
				var due = new List<StoredInstance>();
				var wait = Timeout.InfiniteTimeSpan;
				JobChange[] jobChanges;
				using (_lock.EnterWriteScope()) {
					var now = DateTime.UtcNow;
					while (_phase == Phase.Running && _running < limit && _schedule.Count > 0) {
						var next = _schedule.Min;
						if (next.ScheduledFor > now) {
							wait = TimeSpan.FromMilliseconds(Math.Ceiling(Math.Min((next.ScheduledFor.Value - now).TotalMilliseconds, LongestWait.TotalMilliseconds)));
							break;
						}
						_schedule.Remove(next);
						next.ScheduledFor = null;
						due.Add(next);
						_running++;
					}
					jobChanges = _jobChanges.ToArray();
					_jobChanges.Clear();
					if (_phase == Phase.Stopping && _running == 0 && _calls == 0 && jobChanges.Length == 0)
						break;
				}

				// Each runs beside the loop, which a step that computes must not hold up, and tells the loop when it has ended
				foreach (var instance in due)
					_ = RunDetached(() => RunInstanceAsync(instance));
				if (jobChanges.Length == 0) {
					await _signal.WaitAsync(wait);
					continue;
				}

				// All the changes that have come in are stored with one commit. After a failure the file is opened again, because the space it
				// happened in cannot be trusted.
				Exception jobFailure = null;
				try {
					schedule.Open();
					jobChanges.ForEach(change => schedule.Set(change.InstanceID, change.Step, change.DueTime));
					schedule.Commit();
				} catch (Exception error) {
					Logger.Exception(error, "The stored schedule could not be changed. Instances that sleep without a job are read by the next start.");
					jobFailure = error;
					schedule.Dispose();
				}
				jobChanges.ForEach(change => change.Outcome?.SetResult(jobFailure));
			}
			using (_lock.EnterReadScope())
				if (_failure != null)
					throw new InvalidOperationException("The workflow orchestrator stopped on an error that is no instance's own", _failure);
		} catch (Exception error) {
			// Whoever waits for the start learns why there was none. After a start that succeeded the result is already set.
			Logger.Exception(error, "The workflow orchestrator stopped on an error");
			_started.TrySetException(error);
			throw;
		} finally {
			// Let the calls in progress end, so that no file is open when the run is over, then close the schedule and give up the folder
			NotifyShutdown();
			while (true) {
				using (_lock.EnterReadScope())
					if (_calls == 0)
						break;
				await _signal.WaitAsync();
			}
			schedule?.Dispose();
			claim?.Dispose();
		}
	}

	// Runs the step of Main a due instance is at in a transaction of its own. The loop has counted it as running.
	private async Task RunInstanceAsync(StoredInstance instance) {
		try {
			// It may have ended since it was found due
			if (!await HoldAsync(instance))
				return;
			var changes = new List<Change>();
			DateTime? retryTime = null;
			var hasBegun = false;
			try {
				// A trigger may have moved the instance's time since it was found due, or may have left it suspended. While handlers still hear of
				// what happened to the instance, its step waits for them, and the end of the announcement schedules it again.
				if (instance.Status == WorkflowStatus.Active && instance.DueTime <= DateTime.UtcNow && instance.Announcements == 0) {
					Identify(instance);
					if (instance.CanRun) {
						try {
							await PerformAsync(
								instance,
								async (record, now) => {
									hasBegun = true;
									await instance.Definition.RunAsync(record, now);
									return true;
								},
								changes
							);
						} catch (Exception error) when (hasBegun && !instance.HasEnded) {
							// A step that throws, or whose changes cannot be stored, was rolled back. The error is recorded in a unit of its own.
							Logger.Exception(error, $"A step of workflow instance {instance.ID} ('{instance.Definition.Name}') failed and was rolled back");
							await PerformAsync(
								instance,
								(record, now) => {
									instance.Definition.ApplyError(record, error, now);
									return Task.FromResult(true);
								},
								changes
							);
						}
					} else
						await SuspendAsync(instance, changes);
				}
			} catch (Exception error) {
				// The file says what it said before. When it could not even be opened nothing has run, and it is tried again later, less and less
				// often. After a step has run, running it again without a record of the failure could repeat what it did for ever, so the instance
				// is left for a trigger or for the next start.
				Logger.Exception(error, $"The unit of work of workflow instance {instance.ID} failed and was rolled back");
				if (!hasBegun)
					retryTime = DateTime.UtcNow + OpenRetryInterval * Math.Pow(2, Math.Min(instance.FailedOpens++, MaxOpenRetryDoublings));
			} finally {
				Release(instance);
			}

			// Tell who listens and bring the schedule up to date
			Announce(changes);
			if (retryTime != null)
				Schedule(instance, retryTime);
		} catch (Exception error) {
			// An error that is no instance's own ends the run, which fails with it
			using (_lock.EnterWriteScope())
				_failure ??= error;
			NotifyShutdown();
		} finally {
			using (_lock.EnterWriteScope()) {
				_running--;
				_signal.Set();
			}
		}
	}

	// Runs a workflow's own code on the thread pool, without what the caller's flow carries along, such as a database session or a
	// synchronization context.
	private static Task RunDetached(Func<Task> work) {
		if (ExecutionContext.IsFlowSuppressed())
			return Task.Run(work);
		using (ExecutionContext.SuppressFlow())
			return Task.Run(work);
	}

	// Performs one unit of work on an instance the caller holds: opens its file, does the work on its record and state, and commits
	// what changed together with the starts the work asked for. Work that throws or returns false leaves everything as it was.
	private async Task<bool> PerformAsync(StoredInstance instance, Func<IWorkflowInstance, DateTime, Task<bool>> work, List<Change> changes) {
		var now = DateTime.UtcNow;
		var started = new List<StoredInstance>();
		var isStoring = false;
		IWorkflowInstance record = null;
		await TakeJobAsync(instance).ConfigureAwait(false);
		try {
			// Read the instance, and let those who only want to know about it have what is stored for as long as the unit lasts
			using var space = instance.Definition.OpenFile(_files.GetFilePath(instance.ID), MaxMemory);
			record = instance.Definition.Read(space);
			instance.FailedOpens = 0;
			instance.Holding.Description.TrySetResult(Describe(record, instance.Definition));

			// Do the work. The unit is named in the flow of the work's own code, so that a start it makes can join it from any thread.
			var unit = new UnitOfWork();
			_currentUnit.Value = unit;
			try {
				if (!await work(record, now).ConfigureAwait(false))
					return false;
			} finally {
				using (unit.EnterWriteScope())
					unit.IsOpen = false;
			}

			// The new instances have files of their own, so one transaction cannot cover them and this instance. Their files are written first
			// and say which unit of work of which instance they belong to. The commit of this instance counts that unit, which decides the
			// starts. A process that stops in between leaves files whose unit was never counted, and the next start deletes them.
			isStoring = true;
			record.UnitsOfWork++;
			foreach (var start in unit.Starts) {
				var child = start.Definition.Start(start.State, start.Trigger, start.ID, now);
				child.StartedBy = instance.ID;
				child.StartedInUnit = record.UnitsOfWork;
				started.Add(Track(child));
				CreateFile(start.Definition, child);
			}
			space.Commit();
		} catch (Exception error) when (isStoring) {
			// A commit can report an error after it has happened, for instance when its page files cannot be deleted. The file says whether it
			// did, and as at a start that decides the instances the unit started. When the file cannot tell, the instance is left to a later
			// start, because another unit of work would count in the place of this one.
			Logger.Exception(error, $"The commit of a unit of work of workflow instance {instance.ID} reported an error");
			var hasCommitted = false;
			try {
				hasCommitted = ReadRecord(instance.ID).UnitsOfWork == record.UnitsOfWork;
				if (!hasCommitted)
					started.ForEach(child => DeleteFile(child.ID));
			} catch (Exception second) {
				Forget(instance);
				Logger.Exception(second, $"Workflow instance {instance.ID} could not be read after that. It does not run until a later start has read it.");
			}
			if (!hasCommitted)
				throw;
		}

		// An instance that has ended is stored as ended before its file goes, so a file that cannot be deleted now is not run again
		Note(changes, instance, record.Status, record.Step);
		if (record.Status is WorkflowStatus.Completed or WorkflowStatus.Terminated) {
			Forget(instance);
			try {
				DeleteFile(instance.ID);
			} catch (Exception error) {
				Logger.Exception(error, $"The file of workflow instance {instance.ID}, which has ended, could not be deleted. The next start deletes it.");
			}
		} else
			Update(instance, record);

		// The new instances can be found from here on
		foreach (var child in started) {
			Note(changes, child, child.Status, child.Step);
			_instances[child.ID] = child;
		}
		return true;
	}

	// Suspends an active instance that cannot run, because its workflow was not added or has other steps or another state than those the
	// instance was started on. Only the record is opened, so this works without knowing the class of the state.
	private async Task SuspendAsync(StoredInstance instance, List<Change> changes) {
		await TakeJobAsync(instance).ConfigureAwait(false);
		using var space = WorkflowInstanceFile.Open<UnreadState>(_files.GetFilePath(instance.ID), MaxMemory);
		var record = space.GetAll<WorkflowInstance<UnreadState>>().Single();
		Logger.Error(DescribeMismatch(record) + " It was suspended.");
		record.Status = WorkflowStatus.Suspended;
		record.DueTime = null;
		record.UpdatedOn = DateTime.UtcNow;
		space.Commit();
		Update(instance, record);
		Note(changes, instance, record.Status, record.Step);
	}

	// Starts an instance for whoever asks. A start made by a step or a trigger block joins that unit of work. Any other writes the
	// new instance's file at once, whether or not the orchestrator runs.
	private Guid Start(WorkflowDefinitionBase definition, object state, Enum trigger) {
		Guard.ArgumentNotNull(state, nameof(state));
		Guard.Argument(
			definition.StateType.IsInstanceOfType(state),
			nameof(state),
			$"Workflow '{definition.Name}' takes a state of type {definition.StateType.Name}, not {state.GetType().Name}"
		);

		// The unit of work the call belongs to takes the start for as long as its step runs
		var id = Guid.NewGuid();
		var unit = _currentUnit.Value;
		if (unit != null)
			using (unit.EnterWriteScope())
				if (unit.IsOpen) {
					unit.Starts.Add(new PendingStart(definition, state, trigger, id));
					return id;
				}

		// The instance is known before its file exists, so that a start-up that reads the folder meanwhile leaves the file alone. A stop waits
		// for the call to end.
		using (_lock.EnterWriteScope())
			_calls++;
		try {
			var record = definition.Start(state, trigger, id, DateTime.UtcNow);
			var instance = Track(record);
			instance.IsNew = true;
			using (instance.EnterWriteScope()) {
				var turn = JoinLine(instance);
				Guard.Ensure(turn.IsCompletedSuccessfully, "The line of a new instance is empty");
				instance.Holding.Admission = turn.Result;
			}
			_instances[id] = instance;
			var changes = new List<Change>();
			try {
				CreateFile(definition, record);
				Note(changes, instance, instance.Status, instance.Step);
			} catch {
				Forget(instance);
				DeleteFile(id);
				throw;
			} finally {
				Release(instance);
			}
			Announce(changes);
			return id;
		} finally {
			EndCall();
		}
	}

	// Admits a call that can wait for an instance, once the orchestrator has started. A step cannot make one, because it could wait for its own
	// end.
	private async Task BeginCallAsync() {
		Guard.Ensure(
			_currentUnit.Value is not { IsOpen: true },
			"This call can wait for a unit of work, so it cannot be made from a step or a trigger block. Only StartWorkflow can."
		);
		if (_phase == Phase.Starting)
			await Task.WhenAny(_started.Task).ConfigureAwait(false);
		using (_lock.EnterWriteScope()) {
			Guard.Ensure(_phase == Phase.Running, "The workflow orchestrator is not running");
			_calls++;
		}
	}

	// Ends a call. A stop waits until there is none.
	private void EndCall() {
		using (_lock.EnterWriteScope()) {
			_calls--;
			_signal.Set();
		}
	}

	// Gives the caller an instance to itself once its turn comes. False means that the instance has ended, and the caller then has nothing to
	// let go of.
	private static Task<bool> HoldAsync(StoredInstance instance) {
		Task<ActionScope<AsyncSynchronizedGate>> turn;
		using (instance.EnterWriteScope())
			turn = JoinLine(instance);
		return TakeTurnAsync(instance, turn);
	}

	// Puts the caller in the instance's line, under the instance's write scope, or gives null when the instance has ended. While anybody is in
	// the line its head has a holding, so that those who only want to know about the instance can wait for what the head reads.
	private static Task<ActionScope<AsyncSynchronizedGate>> JoinLine(StoredInstance instance) {
		if (instance.HasEnded)
			return null;
		instance.InLine++;
		instance.Holding ??= new Holding();
		return instance.Gate.EnterScopeAsync();
	}

	// Waits for the caller's turn in the line and keeps its admission with the holding. False means that the instance ended while the caller
	// waited, and the caller has let go again.
	private static async Task<bool> TakeTurnAsync(StoredInstance instance, Task<ActionScope<AsyncSynchronizedGate>> turn) {
		if (turn == null)
			return false;
		var admission = await turn.ConfigureAwait(false);
		using (instance.EnterWriteScope()) {
			instance.Holding.Admission = admission;
			if (!instance.HasEnded)
				return true;
		}
		LetGo(instance);
		return false;
	}

	// Lets go of an instance, with its file closed and with a job when it sleeps, and admits whoever is next in its line.
	private void Release(StoredInstance instance) {
		PutJob(instance);
		LetGo(instance);
	}

	// Leaves the instance's line. The next in line has a new holding before the gate admits it, and those who waited for what the caller read
	// learn that it read nothing for them.
	private static void LetGo(StoredInstance instance) {
		Holding holding;
		using (instance.EnterWriteScope()) {
			holding = instance.Holding;
			instance.InLine--;
			instance.Holding = instance.InLine > 0 ? new Holding() : null;
			holding.Admission.Dispose();
		}
		holding.Description.TrySetResult(null);
	}

	// Copies the instances the orchestrator knows, so that they can be worked through without the dictionary's scope.
	private StoredInstance[] SnapshotInstances() {
		using (_instances.EnterReadScope())
			return _instances.Values.ToArray();
	}

	// Takes an instance that has ended, or that nothing may run before the next start, out of the orchestrator's memory. The caller holds
	// it.
	private void Forget(StoredInstance instance) {
		Guard.Ensure(_instances.Remove(instance.ID), $"Workflow instance {instance.ID} was already forgotten");
		using (instance.EnterWriteScope())
			instance.HasEnded = true;
	}

	// Brings what the orchestrator remembers of an instance in line with what was stored. The caller holds it.
	private void Update(StoredInstance instance, IWorkflowInstance record) {
		using (_lock.EnterWriteScope()) {
			instance.Status = record.Status;
			instance.Step = record.Step;
			instance.DueTime = record.DueTime;
		}
	}

	// Notes a committed unit of work for its announcement. The caller holds the instance or is the only one that knows it.
	private void Note(List<Change> changes, StoredInstance instance, WorkflowStatus status, int step) {
		using (_lock.EnterWriteScope())
			instance.Announcements++;
		changes.Add(new Change(instance, status, step));
	}

	// Announces committed units of work and then brings the schedule in line with them, so an instance's next step waits for the handlers. A
	// handler that throws is the handler's fault and stops nothing. No instance is held here, so a handler may call the orchestrator.
	private void Announce(IReadOnlyCollection<Change> changes) {
		foreach (var change in changes) {
			try {
				WorkflowChanged?.Invoke(change.Instance.ID, change.Status, change.Step);
			} catch (Exception error) {
				Logger.Exception(error, "A WorkflowChanged handler failed");
			}
		}
		using (_lock.EnterWriteScope())
			foreach (var change in changes) {
				change.Instance.Announcements--;
				change.Instance.IsNew = false;
				Schedule(change.Instance);
			}
	}

	// Puts an instance on the schedule in memory, in the place of what the schedule held for it, and wakes the loop when the instance is the next
	// to fall due. One that is not active or has ended is taken off. The instance is not due before the given time, when there is one.
	private void Schedule(StoredInstance instance, DateTime? earliest = null) {
		using (_lock.EnterWriteScope()) {
			// An orchestrator that does not run has no schedule, and its start reads every instance
			if (_phase != Phase.Running)
				return;

			// The schedule is sorted by the time, so the instance is taken off before its time changes
			if (instance.ScheduledFor != null)
				_schedule.Remove(instance);
			instance.ScheduledFor = instance.HasEnded || instance.Status != WorkflowStatus.Active ? null : instance.DueTime;
			if (instance.ScheduledFor == null)
				return;
			if (earliest > instance.ScheduledFor)
				instance.ScheduledFor = earliest;
			_schedule.Add(instance);
			if (_schedule.Min == instance)
				_signal.Set();
		}
	}
}
