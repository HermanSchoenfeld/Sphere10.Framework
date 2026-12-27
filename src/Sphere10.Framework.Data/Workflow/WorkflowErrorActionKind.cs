// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Workflow;

/// <summary>What a <see cref="WorkflowErrorAction"/> asks for after a step of <c>Main</c> has thrown.</summary>
public enum WorkflowErrorActionKind {

	/// <summary>The instance leaves the schedule and waits to be resumed or terminated.</summary>
	Suspend,

	/// <summary>The instance executes the failed step again after an interval.</summary>
	RetryAfter,

	/// <summary>The instance ends and is deleted.</summary>
	Terminate
}
