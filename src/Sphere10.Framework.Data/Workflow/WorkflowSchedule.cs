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

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// The scheduler's Object Space, which holds a job for every instance that sleeps, so that a start need not read the instances to know when
/// they are due. It is open for as long as the orchestrator runs, and only the orchestrator's loop uses it.
/// </summary>
/// <remarks>
/// The instances are stored in files of their own, so one transaction cannot cover an instance and its job. The orchestrator takes an
/// instance's job out before it works on the instance and puts it back when the instance sleeps again. A job that is there is therefore
/// true, and the file of an instance without one says when the instance is due. Everything here follows from those files.
/// </remarks>
internal sealed class WorkflowSchedule : IDisposable {

	/// <summary>The cluster size of the file. A job takes less than a hundred bytes.</summary>
	private const int ClusterSize = 256;

	private readonly string _path;
	private readonly Dictionary<Guid, WorkflowJob> _jobs;
	private FileObjectSpace _space;

	/// <summary>Creates the schedule without opening its file.</summary>
	public WorkflowSchedule(string path) {
		Guard.ArgumentNotNullOrWhitespace(path, nameof(path));
		_path = path;
		_jobs = new Dictionary<Guid, WorkflowJob>();
	}

	/// <summary>The stored jobs.</summary>
	public IReadOnlyCollection<WorkflowJob> Jobs => _jobs.Values;

	/// <summary>Opens the file, unless it is open, and reads its jobs. A file that does not exist is created.</summary>
	public void Open() {
		// A file that opens but cannot be read is closed again
		if (_space != null)
			return;
		try {
			var builder = WorkflowFile.Prepare(_path, ClusterSize);
			builder
				.AddDimension<WorkflowJob>(true)
				.WithChangeTrackingVia(job => job.Dirty)
				.Done();
			_space = (FileObjectSpace)builder.Build();
			foreach (var job in _space.GetAll<WorkflowJob>().ToArray())
				_jobs.Add(job.InstanceID, job);
		} catch {
			Dispose();
			throw;
		}
	}

	/// <summary>Deletes the file, whatever it holds, and opens an empty one in its place.</summary>
	public void Recreate() {
		Dispose();
		var pages = WorkflowFile.GetPagesFolder(_path);
		if (Directory.Exists(pages))
			Directory.Delete(pages, true);
		File.Delete(_path);
		Open();
	}

	/// <summary>Adds, changes or removes the job of an instance, which <see cref="Commit"/> stores.</summary>
	/// <param name="instanceID">The instance.</param>
	/// <param name="step">The step the instance sleeps at.</param>
	/// <param name="dueTime">When the instance is due, or null when it does not sleep and has no job.</param>
	public void Set(Guid instanceID, int step, DateTime? dueTime) {
		// An instance that does not sleep has no job
		var isStored = _jobs.TryGetValue(instanceID, out var job);
		if (dueTime == null) {
			if (isStored) {
				_space.Delete(job);
				_jobs.Remove(instanceID);
			}
			return;
		}

		// One that sleeps has one job
		job ??= new WorkflowJob { InstanceID = instanceID };
		job.Step = step;
		job.DueTime = dueTime.Value;
		if (!isStored) {
			_space.AcceptNew(job);
			_jobs.Add(instanceID, job);
		}
	}

	/// <summary>Stores what was set since the last commit.</summary>
	public void Commit()
		=> _space.Commit();

	/// <summary>Closes the file. What was not committed is dropped, and the file can be opened again.</summary>
	public void Dispose() {
		// A space whose commit failed may fail here as well. The failure was already reported, and the file says what it says.
		var space = _space;
		_space = null;
		_jobs.Clear();
		if (space != null)
			Tools.Exceptions.ExecuteIgnoringException(space.Dispose);
	}
}
