// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework;

/// <summary>
/// Runs <see cref="IJob"/> jobs on their schedules. The application host registers <see cref="Scheduler.Asynchronous"/> as the default, so a
/// service schedules work through an injected scheduler instead of the static instance, and a test or a host can supply its own.
/// </summary>
public interface IScheduler {
	/// <summary>Whether the scheduler is running jobs, waiting for the next one, or off.</summary>
	SchedulerStatus Status { get; }

	/// <summary>The jobs the scheduler holds, scheduled or paused.</summary>
	IEnumerable<IJob> GetJobs();

	/// <summary>Adds a job, whose schedules decide when it runs.</summary>
	void AddJob(IJob job);

	/// <summary>Removes a job, so that none of its schedules runs again. A run in progress is not stopped.</summary>
	void RemoveJob(IJob job);

	/// <summary>Stops a job from running until it is resumed.</summary>
	void PauseJob(IJob job);

	/// <summary>Lets a paused job run on its schedules again.</summary>
	void ResumeJob(IJob job);
}
