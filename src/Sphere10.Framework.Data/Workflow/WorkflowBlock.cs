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
/// One block of a workflow as its builder recorded it: <c>Main</c>, a command or a trigger block, with the steps directly inside it.
/// </summary>
/// <typeparam name="TState">The class of the state the workflow's steps share.</typeparam>
internal sealed class WorkflowBlock<TState>
	where TState : class {

	/// <summary>Which of the three kinds of block this is.</summary>
	public WorkflowBlockKind Kind { get; set; }

	/// <summary>A command's name, which is a string label in the workflow's lookup.</summary>
	public string Label { get; set; }

	/// <summary>The trigger a trigger block runs for.</summary>
	public Enum Trigger { get; set; }

	/// <summary>The steps directly inside the block, in order. A command's first step is the label its name stands for.</summary>
	public WorkflowStep<TState>[] Steps { get; set; }

	/// <summary>The block's name for people, shown in listings and messages.</summary>
	public string Name
		=> Kind switch {
			WorkflowBlockKind.Main => "Main",
			WorkflowBlockKind.Command => $"Command {Label}",
			_ => $"OnTrigger {Trigger}"
		};
}
