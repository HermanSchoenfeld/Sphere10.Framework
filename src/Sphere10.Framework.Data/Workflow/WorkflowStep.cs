// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;
using Stateless;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// One step of a workflow as its builder recorded it: its number, the verb that added it and what that verb was given. The definition
/// turns each step into the Stateless configuration of the state with the same number.
/// </summary>
/// <typeparam name="TState">The class of the state the workflow's steps share.</typeparam>
internal sealed class WorkflowStep<TState>
	where TState : class {

	/// <summary>The step's internal label, which is its state in the Stateless machine.</summary>
	public int Number { get; set; }

	/// <summary>The verb that added the step.</summary>
	public WorkflowStepKind Kind { get; set; }

	/// <summary>The step's name for people, shown in listings, the history and the diagram.</summary>
	public string Name { get; set; }

	/// <summary>The <c>If</c> or <c>While</c> step that contains this one, or null for a step directly in its block.</summary>
	public WorkflowStep<TState> Parent { get; set; }

	/// <summary>The <c>Main</c>, command or trigger block the step belongs to. <c>Build</c> sets it.</summary>
	public WorkflowBlock<TState> Block { get; set; }

	/// <summary>The steps an <c>If</c> or a <c>While</c> contains, in order.</summary>
	public WorkflowStep<TState>[] Children { get; set; } = Array.Empty<WorkflowStep<TState>>();

	/// <summary>The number of the step <c>Next</c> leads to, or the end of the block. <c>Build</c> sets it.</summary>
	public int Following { get; set; }

	/// <summary>The string label a <c>Label</c> places, a <c>GoTo</c> or <c>GoToIf</c> jumps to, or a <c>Call</c> runs.</summary>
	public string Label { get; set; }

	/// <summary>The method an <c>Execute</c> runs, in the one shape the four accepted shapes are adapted to.</summary>
	public Func<TState, ValueTask<StepResult>> Method { get; set; }

	/// <summary>The condition of an <c>If</c>, a <c>While</c> or a <c>GoToIf</c>.</summary>
	public Func<TState, bool> Condition { get; set; }

	/// <summary>How long a <c>Delay</c> sleeps, read from the state on arrival.</summary>
	public Func<TState, TimeSpan> Duration { get; set; }

	/// <summary>The caller's <c>statelessBuilder</c> callback, applied after the verb's own Stateless calls.</summary>
	public Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> Configure { get; set; }

	/// <summary>Whether the engine moves through the step without resting at it, which is so for parents, labels and jumps.</summary>
	public bool IsPassThrough
		=> Kind is WorkflowStepKind.Root or WorkflowStepKind.If or WorkflowStepKind.While or WorkflowStepKind.Label or WorkflowStepKind.GoTo or WorkflowStepKind.GoToIf;
}
