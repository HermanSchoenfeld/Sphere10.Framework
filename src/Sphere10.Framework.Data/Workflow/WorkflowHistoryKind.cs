// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Workflow;

/// <summary>What a <see cref="WorkflowHistoryRecord"/> records.</summary>
public enum WorkflowHistoryKind {

	/// <summary>The instance was created and arrived at its first step.</summary>
	Started,

	/// <summary>A step of <c>Main</c> was executed.</summary>
	Step,

	/// <summary>A trigger was handled.</summary>
	Trigger,

	/// <summary>A step of <c>Main</c> threw and the workflow's error handler was asked what to do.</summary>
	Error,

	/// <summary>A suspended instance was put back on the schedule.</summary>
	Resumed
}
