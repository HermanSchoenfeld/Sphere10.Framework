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
using System.Timers;
using Timer = System.Timers.Timer;

namespace Sphere10.Framework;

public class Scheduler<TJob, TJobSchedule> : SyncDisposable where TJob : class, IJob where TJobSchedule : class, IJobSchedule, IComparable<TJobSchedule> {
	private readonly SynchronizedObject _threadLock; // guards the status, and serializes start, stop, interrupt and their notifications
	private readonly ElapsedEventHandler _timerHandler;
	private readonly Timer _timer;
	private readonly SynchronizedHeap<TJobSchedule> _timeLine;
	private readonly SynchronizedCollection<TJobSchedule> _userPausedJobs;

	public event EventHandlerEx<TJob, JobStatus, JobStatus> JobStatusChanged;
	public event EventHandlerEx<SchedulerStatus, SchedulerStatus> StatusChanged;

	#region Constructors

	public Scheduler() : this(SchedulerPolicy.DontThrow) {
	}

	public Scheduler(SchedulerPolicy policy, ILogger logger = null) {
		_threadLock = new SynchronizedObject();
		_timer = new Timer {
			AutoReset = false,
			SynchronizingObject = null
		};
		_timerHandler = (sender, args) => RunPendingJobs();
		_timer.Elapsed += _timerHandler;
		_timeLine = new SynchronizedHeap<TJobSchedule>();
		_userPausedJobs = new SynchronizedCollection<TJobSchedule>();
		Policy = policy;
		Log = logger ?? new NoOpLogger();
	}

	#endregion

	#region Properties

	public SchedulerStatus Status {
		get {
			using (_threadLock.EnterReadScope())
				return field;
		}
		private set;
	}

	public SchedulerPolicy Policy { get; set; }

	protected ILogger Log { get; }

	public Action<TJob> OnBeforeJobBegin { get; set; }

	public Action<TJob> OnAfterJobEnd { get; set; }

	public Action<TJob, Exception> OnJobError { get; set; }

	#endregion

	#region Methods

	public virtual IEnumerable<TJob> GetJobs() {
		Log.Debug($"Scheduler GetJobs");
		using (_timeLine.EnterReadScope()) {
			return _timeLine.Select(s => (TJob)s.Job).Concat(_userPausedJobs.Select(s => (TJob)s.Job)).Distinct().ToArray();
		}
	}

	public virtual void AddJob(TJob job) {
		Guard.ArgumentNotNull(job, "job");
		Guard.ArgumentNotNull(job.Schedules, "job.Schedules");

		// Check asychronous/sychronous jobs. Make sure:
		// - Asychronous jobs can't be added to a sychronous scheduler; and
		// - Sychronous jobs can't be added to an asychronous scheduler.
		var jobIsAsynchronus = job.Policy.HasFlag(JobPolicy.Asyncronous);
		var schedulerIsAsynchronous = !Policy.HasFlag(SchedulerPolicy.ForceSyncronous);

		if ((jobIsAsynchronus && !schedulerIsAsynchronous) || (!jobIsAsynchronus && schedulerIsAsynchronous)) {
			var jobText = jobIsAsynchronus ? "asychronous" : "sychronous";
			var schedulerText = schedulerIsAsynchronous ? "asychronous" : "sychronous";
			throw new InvalidOperationException($"Cannot run {jobText} job on {schedulerText} scheduler (check job and scheduler policies)");
		}

		Log.Debug($"Scheduler Added {job.Name}");
		try {
			if (job.Log == null) {
				job.Log = Log;
			}

			_timer.Stop();
			UpdateJobStatus(job, JobStatus.Initialized);
			// Add all the schedules to the timeline
			using (_timeLine.EnterWriteScope()) {
				job.Schedules.ForEach(s => _timeLine.Add((TJobSchedule)s));
			}
			UpdateJobStatus(job, Status != SchedulerStatus.Off ? JobStatus.Scheduled : JobStatus.Paused);
		} catch {
			if (!Policy.HasFlag(SchedulerPolicy.DontThrow))
				throw;
		} finally {
			RestartTimer();
		}
	}

	public virtual void RemoveJob(TJob job) {
		try {
			Log.Debug($"Scheduler Removed {job.Name}");
			_timer.Stop();
			using (_timeLine.EnterWriteScope()) {
				_timeLine.Where(t => t.Job == job).ToArray().ForEach(s => _timeLine.Remove(s));
			}
			using (_userPausedJobs.EnterWriteScope()) {
				_userPausedJobs.Where(t => t.Job == job).ToArray().ForEach(s => _userPausedJobs.Remove(s));
			}
			UpdateJobStatus(job, JobStatus.Uninitalized);
		} catch {
			if (!Policy.HasFlag(SchedulerPolicy.DontThrow))
				throw;
		} finally {
			RestartTimer();
		}
	}

	public virtual void PauseJob(TJob job) {
		try {
			Log.Debug($"Scheduler Paused {job.Name}");
			_timer.Stop();
			TJobSchedule[] jobSchedules;
			using (_timeLine.EnterReadScope()) {
				jobSchedules = _timeLine.Where(s => s.Job == job).ToArray();
			}
			using (_timeLine.EnterWriteScope()) {
				jobSchedules.ForEach(s => _timeLine.Remove(s));
			}
			using (_userPausedJobs.EnterWriteScope()) {
				jobSchedules.ForEach(s => _userPausedJobs.Add(s));
			}
			UpdateJobStatus(job, JobStatus.Paused);
		} catch {
			if (!Policy.HasFlag(SchedulerPolicy.DontThrow))
				throw;
		} finally {
			RestartTimer();
		}
	}

	public virtual void ResumeJob(TJob job) {
		try {
			Log.Debug($"Scheduler Resumed {job.Name}");
			_timer.Stop();
			TJobSchedule[] jobSchedules = null;
			using (_userPausedJobs.EnterReadScope()) {
				jobSchedules = _userPausedJobs.Where(s => s.Job == job).ToArray();
			}
			using (_userPausedJobs.EnterWriteScope()) {
				jobSchedules.ForEach(s => _userPausedJobs.Remove(s));
			}
			using (_timeLine.EnterWriteScope()) {
				jobSchedules.ForEach(s => _timeLine.Add(s));
			}
			UpdateJobStatus(job, Status != SchedulerStatus.Off ? JobStatus.Scheduled : JobStatus.Paused);
		} catch {
			if (!Policy.HasFlag(SchedulerPolicy.DontThrow))
				throw;
		} finally {
			RestartTimer();
		}
	}

	public virtual void RescheduleJob(TJob job) {
		try {
			Log.Debug($"Scheduler Rescheduled {job.Name}");
			_timer.Stop();
			SynchronizedCollection<TJobSchedule> jobLocation;
			using (_userPausedJobs.EnterReadScope()) {
				jobLocation = _userPausedJobs.Any(t => t.Job == job) ? _userPausedJobs : _timeLine;
			}

			using (jobLocation.EnterWriteScope()) {
				jobLocation.Where(t => t.Job == job).ToArray().ForEach(s => jobLocation.Remove(s));
				job.Schedules.ForEach(s => jobLocation.Add((TJobSchedule)s));
			}

			if (jobLocation == _timeLine && Status != SchedulerStatus.Off) {
				UpdateJobStatus(job, JobStatus.Scheduled);
			} else {
				UpdateJobStatus(job, JobStatus.Paused);
			}
		} catch {
			if (!Policy.HasFlag(SchedulerPolicy.DontThrow))
				throw;
		} finally {
			RestartTimer();
		}
	}

	public virtual void Start() {
		// Statuses change and are announced under the scope, so handlers hear of the changes in the order they happened
		Log.Debug($"Scheduler Start");
		using (_threadLock.EnterWriteScope()) {
			if (Status != SchedulerStatus.Off)
				return;
			foreach (var job in GetScheduledJobs())
				UpdateJobStatus(job, JobStatus.Scheduled);
			UpdateStatus(SchedulerStatus.Idle);
			RestartTimer();
		}
	}

	public virtual void Stop() {
		// Statuses change and are announced under the scope, so handlers hear of the changes in the order they happened
		Log.Debug($"Scheduler Stop");
		using (_threadLock.EnterWriteScope()) {
			if (Status != SchedulerStatus.Off) {
				_timer.Stop();
				foreach (var job in GetScheduledJobs())
					UpdateJobStatus(job, JobStatus.Paused);
				UpdateStatus(SchedulerStatus.Off);
			}
		}
	}

	public bool InterruptWith(TJob job) {
		// A start or stop from another thread waits for the interruption to end
		Log.Debug($"Scheduler InterruptWith {job.Name}");
		using (_threadLock.EnterWriteScope()) {
			var result = false;
			var needsRestart = Status != SchedulerStatus.Off;
			if (needsRestart)
				Stop();

			try {
				var jobStatus = job.Status;
				UpdateJobStatus(job, JobStatus.Scheduled);
				ExecuteJob(job);
				UpdateJobStatus(job, jobStatus);
				result = true;
			} catch (Exception error) {
				Log.Error(error.ToDiagnosticString());
				needsRestart = false;
			}

			if (needsRestart)
				Start();

			return result;
		}
	}

	#endregion

	#region Auxillary methods

	public SchedulerSerializableSurrogate ToSerializableSurrogate() {
		using (_timeLine.EnterReadScope()) {
			return new SchedulerSerializableSurrogate {
				Jobs =
					_timeLine
						.Select(t => t.Job)
						.Distinct()
						.Select(j => j.ToSerializableSurrogate())
						.ToArray()
			};
		}
	}

	public void FromSerializableSurrogate(SchedulerSerializableSurrogate schedulerSurrogate) {
		foreach (var jobSurrogate in schedulerSurrogate.Jobs) {
			var job = new SchedulerJob();
			job.FromSerializableSurrogate(jobSurrogate);

			AddJob(job as TJob);
		}
	}

	protected void RunPendingJobs() {
		Log.Debug($"Scheduler RunPendingJobs");
		var currentStatus = Status;

		if (currentStatus == SchedulerStatus.Off)
			return;

		UpdateStatus(SchedulerStatus.On);

		// this loop is optimized for thread-safety with minimal locking
		while (true) {
			// Take the next job from the pile 
			TJobSchedule schedule;
			using (_timeLine.EnterWriteScope()) {
				if (_timeLine.Count == 0 || _timeLine.Peek().NextStartTime > DateTime.UtcNow)
					break;
				schedule = _timeLine.Pop();
			}
			// Execute the job (ignoring return value -- its for subclasses only
			if (!Policy.HasFlag(SchedulerPolicy.ForceSyncronous) && schedule.Job.Policy.HasFlag(JobPolicy.Asyncronous)) {
				Tools.Threads.QueueAction(RunSchedule, schedule);
			} else {
				RunSchedule(schedule);
			}
		}
		if (Status == SchedulerStatus.On)
			UpdateStatus(SchedulerStatus.Idle);

		RestartTimer();
	}

	private void RunSchedule(TJobSchedule schedule) {
		var start = DateTime.UtcNow;
		var job = schedule.Job;
		schedule.NotifyStart(start);
		if (schedule.ReschedulePolicy == ReschedulePolicy.OnStart)
			Reschedule(schedule);
		ExecuteJob((TJob)job);
		var end = DateTime.UtcNow;
		schedule.NotifyExecution(start, end);
		if (schedule.ReschedulePolicy == ReschedulePolicy.OnFinish)
			Reschedule(schedule);
	}

	/// <summary>Queues the next iteration. A job removed while its schedule was queued or running leaves the timeline; a paused one waits with the paused jobs.</summary>
	private void Reschedule(TJobSchedule schedule) {
		if (schedule.IterationsRemaining == 0)
			return;
		switch (schedule.Job.Status) {
			case JobStatus.Uninitalized:
			case JobStatus.Error:
				return;
			case JobStatus.Paused:
				_userPausedJobs.Add(schedule);
				return;
			default:
				_timeLine.Add(schedule);
				RestartTimer();
				return;
		}
	}

	private void ExecuteJob(TJob job) {
		Log.Debug($"Scheduler ExecuteJob ${job.Name}");
		Guard.ArgumentNotNull(job, "job");

		try {
			if (!job.Status.IsIn(JobStatus.Scheduled, JobStatus.Completed))
				return;

			UpdateJobStatus(job, JobStatus.Started);

			OnBeforeJobBegin?.Invoke(job);
			job.Execute();
			OnAfterJobEnd?.Invoke(job);
		} catch (Exception error) {
			OnJobError?.Invoke(job, error);

			Log.Error(error.ToDiagnosticString());
			if (Policy.HasFlag(SchedulerPolicy.RemoveJobOnError)) {
				RemoveJob(job);
				UpdateJobStatus(job, JobStatus.Error);
			}
			if (!Policy.HasFlag(SchedulerPolicy.DontThrow))
				throw;
		} finally {
			if (job.Status == JobStatus.Started)
				Tools.Exceptions.ExecuteIgnoringException(() => UpdateJobStatus(job, JobStatus.Completed));
		}
	}

	protected void RestartTimer() {
		Log.Debug($"Scheduler RestartTimer");
		if (Status == SchedulerStatus.Off || Status == SchedulerStatus.On)
			return;

		var shouldDispose = false;
		using (_timeLine.EnterReadScope()) {
			if (_timeLine.Count > 0) {
				// System.Timers.Timer takes at most int.MaxValue milliseconds (about 24.8 days); .NET 8 overflows on more. A later start re-arms
				// the timer when it fires, because the elapsed handler runs only the schedules that are due.
				_timer.Interval =
					_timeLine
						.Peek()
						.NextStartTime
						.Subtract(DateTime.UtcNow)
						.TotalMilliseconds
						.ClipTo(1, int.MaxValue);
				Log.Debug($"Scheduler RestartTimer Interval = {_timer.Interval}");
				_timer.Start();
			} else {
				_timer.Stop();
				shouldDispose = Policy.HasFlag(SchedulerPolicy.DisposeWhenFinished);
			}
		}
		if (shouldDispose)
			Dispose();
	}

	protected void UpdateJobStatus(TJob job, JobStatus status) {
		Log.Debug($"Scheduler UpdateJobStatus {job.Name} -> {status}");
		var oldStatus = job.Status;
		if (oldStatus != status) {
			job.Status = status;
			ExecuteSafely(() => JobStatusChanged?.Invoke(job, oldStatus, job.Status));
		}
	}

	protected void UpdateStatus(SchedulerStatus status) {
		// The status changes and is announced under the scope, so handlers hear of the changes in the order they happened
		Log.Debug($"Scheduler UpdateStatus {status}");
		using (_threadLock.EnterWriteScope()) {
			var oldStatus = Status;
			if (oldStatus != status) {
				Status = status;
				ExecuteSafely(() => StatusChanged?.Invoke(oldStatus, status));
			}
		}
	}

	protected override void DisposeInternal() {
		_timer.Stop();
		_timer.Elapsed -= _timerHandler;
		_timeLine.Clear();
		_userPausedJobs.Clear();
		Tools.Exceptions.ExecuteIgnoringException(() => Log.Debug("Scheduler Disposed"));
	}

	// The jobs on the timeline, copied under its read scope so that status handlers never run inside it
	private TJob[] GetScheduledJobs() {
		using (_timeLine.EnterReadScope())
			return _timeLine.Select(t => (TJob)t.Job).Distinct().ToArray();
	}

	private void ExecuteSafely(Action action) {
		try {
			action?.Invoke();
		} catch (Exception error) {
			Log.Error(error.ToDiagnosticString());
			if (!Policy.HasFlag(SchedulerPolicy.DontThrow))
				throw;
		}
	}

	#endregion

}


public class Scheduler<TJob> : Scheduler<TJob, IJobSchedule> where TJob : class, IJob {

	public Scheduler()
		: base() {
	}

	public Scheduler(SchedulerPolicy policy, ILogger logger = null)
		: base(policy, logger) {
	}
}


public class Scheduler : Scheduler<IJob, IJobSchedule>, IScheduler {
	private static readonly Scheduler _asynchronousScheduler;
	private static readonly Scheduler _synchronousScheduler;

	static Scheduler() {
		_asynchronousScheduler = new Scheduler(SchedulerPolicy.DontThrow | SchedulerPolicy.RemoveJobOnError);
		_asynchronousScheduler.Start();

		_synchronousScheduler = new Scheduler(SchedulerPolicy.DontThrow | SchedulerPolicy.RemoveJobOnError | SchedulerPolicy.ForceSyncronous);
		_synchronousScheduler.Start();
	}

	public Scheduler() : base() {
	}

	public Scheduler(SchedulerPolicy policy, ILogger logger = null) : base(policy, logger) {
	}

	public static Scheduler Asynchronous => _asynchronousScheduler;
	public static Scheduler Synchronous => _synchronousScheduler;
}

