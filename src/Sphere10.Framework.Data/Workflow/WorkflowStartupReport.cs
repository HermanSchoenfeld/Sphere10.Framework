// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// What a <see cref="WorkflowOrchestrator"/> found in its file store when it began to run. It has read the record of every instance once
/// by then, and no instance's state.
/// </summary>
public sealed class WorkflowStartupReport {

	/// <summary>How many instances are active. Each is on the schedule.</summary>
	public int ActiveInstances { get; init; }

	/// <summary>How many instances are suspended. They stay until they are resumed or terminated.</summary>
	public int SuspendedInstances { get; init; }

	/// <summary>
	/// The instances whose files could not be read, because another process has the file open or the file is damaged. They are logged and
	/// left as they are, nothing runs them, and the next start reads them again. The file of an instance that sleeps is not read at the
	/// start, so a fault in it shows when the instance is due.
	/// </summary>
	public Guid[] UnreadableInstances { get; init; }
}
