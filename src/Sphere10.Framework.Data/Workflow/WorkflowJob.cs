// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Generators;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// What the stored schedule holds of a sleeping instance. These members are the layout of the schedule's file. A build that changes them
/// gives that file another name, and its first start makes the schedule again from the instances.
/// </summary>
[AutoDirty(nameof(Dirty))]
internal sealed partial class WorkflowJob {

	/// <summary>The instance that sleeps. It is an ID and not a reference, because the instance is an Object Space of its own.</summary>
	public partial Guid InstanceID { get; set; }

	/// <summary>The step the instance sleeps at.</summary>
	public partial int Step { get; set; }

	/// <summary>The UTC time from which the instance is due.</summary>
	public partial DateTime DueTime { get; set; }

	/// <summary>Set when a member changes, so the Object Space saves the job.</summary>
	[Transient]
	public bool Dirty { get; set; }
}
