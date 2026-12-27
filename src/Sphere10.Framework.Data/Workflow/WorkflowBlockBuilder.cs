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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Stateless;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// Adds the steps of one block of a workflow. A <c>Main</c>, <c>Command</c>, <c>OnTrigger</c>, <c>If</c> or <c>While</c> callback receives
/// one and chains the flow verbs on it.
/// </summary>
/// <remarks>
/// Every verb adds one step, which is one state of the workflow's Stateless machine. The optional <c>statelessBuilder</c> callback of a
/// verb receives that state's Stateless configuration, after the verb has made its own Stateless calls on it. A callback that needs the
/// state in a hook takes the instance as a second argument and reads <see cref="WorkflowInstance{TState}.State"/> inside the hook.
/// A callback runs every time a machine is created, and once in <c>Build</c> with an instance that has no state.
/// </remarks>
/// <typeparam name="TState">The class of the state every step, condition and delay receives.</typeparam>
public sealed class WorkflowBlockBuilder<TState>
	where TState : class {
	private readonly WorkflowStepNumbering _numbering;
	private readonly WorkflowStep<TState> _parent;
	private readonly List<WorkflowStep<TState>> _steps = new();

	/// <summary>Creates the builder of a block, or of the children of an <c>If</c> or a <c>While</c> when a parent is given.</summary>
	internal WorkflowBlockBuilder(WorkflowStepNumbering numbering, WorkflowStep<TState> parent = null) {
		_numbering = numbering;
		_parent = parent;
	}

	/// <summary>The steps added so far, in order.</summary>
	internal WorkflowStep<TState>[] Steps => _steps.ToArray();

	/// <summary>Adds a step that runs a method with the state and then moves on.</summary>
	public WorkflowBlockBuilder<TState> Execute(
		Action<TState> step,
		Action<StateMachine<int, Enum>.StateConfiguration> statelessBuilder = null,
		[CallerArgumentExpression(nameof(step))] string name = null
	)
		=> Execute(step, Adapt(statelessBuilder), name);

	/// <summary>Adds a step that runs a method with the state and then moves on, with a Stateless callback that receives the instance.</summary>
	public WorkflowBlockBuilder<TState> Execute(
		Action<TState> step,
		Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> statelessBuilder,
		[CallerArgumentExpression(nameof(step))] string name = null
	) {
		// The method asks for nothing, so the workflow moves to the step that follows
		Guard.ArgumentNotNull(step, nameof(step));
		return AddExecute(
			state => {
				step(state);
				return new ValueTask<StepResult>(StepResult.Next);
			},
			statelessBuilder,
			name
		);
	}

	/// <summary>Adds a step that awaits a method with the state and then moves on.</summary>
	public WorkflowBlockBuilder<TState> Execute(
		Func<TState, Task> step,
		Action<StateMachine<int, Enum>.StateConfiguration> statelessBuilder = null,
		[CallerArgumentExpression(nameof(step))] string name = null
	)
		=> Execute(step, Adapt(statelessBuilder), name);

	/// <summary>Adds a step that awaits a method with the state and then moves on, with a Stateless callback that receives the instance.</summary>
	public WorkflowBlockBuilder<TState> Execute(
		Func<TState, Task> step,
		Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> statelessBuilder,
		[CallerArgumentExpression(nameof(step))] string name = null
	) {
		// The method asks for nothing, so the workflow moves to the step that follows once it has completed
		Guard.ArgumentNotNull(step, nameof(step));
		return AddExecute(
			async state => {
				await step(state);
				return StepResult.Next;
			},
			statelessBuilder,
			name
		);
	}

	/// <summary>Adds a step that runs a method with the state and does what its result asks for.</summary>
	public WorkflowBlockBuilder<TState> Execute(
		Func<TState, StepResult> step,
		Action<StateMachine<int, Enum>.StateConfiguration> statelessBuilder = null,
		[CallerArgumentExpression(nameof(step))] string name = null
	)
		=> Execute(step, Adapt(statelessBuilder), name);

	/// <summary>Adds a step that runs a method with the state and does what its result asks for, with a Stateless callback that receives the instance.</summary>
	public WorkflowBlockBuilder<TState> Execute(
		Func<TState, StepResult> step,
		Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> statelessBuilder,
		[CallerArgumentExpression(nameof(step))] string name = null
	) {
		// The method's result says what the workflow does next
		Guard.ArgumentNotNull(step, nameof(step));
		return AddExecute(state => new ValueTask<StepResult>(step(state)), statelessBuilder, name);
	}

	/// <summary>Adds a step that awaits a method with the state and does what its result asks for.</summary>
	public WorkflowBlockBuilder<TState> Execute(
		Func<TState, Task<StepResult>> step,
		Action<StateMachine<int, Enum>.StateConfiguration> statelessBuilder = null,
		[CallerArgumentExpression(nameof(step))] string name = null
	)
		=> Execute(step, Adapt(statelessBuilder), name);

	/// <summary>Adds a step that awaits a method with the state and does what its result asks for, with a Stateless callback that receives the instance.</summary>
	public WorkflowBlockBuilder<TState> Execute(
		Func<TState, Task<StepResult>> step,
		Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> statelessBuilder,
		[CallerArgumentExpression(nameof(step))] string name = null
	) {
		// The method's result says what the workflow does next
		Guard.ArgumentNotNull(step, nameof(step));
		return AddExecute(state => new ValueTask<StepResult>(step(state)), statelessBuilder, name);
	}

	/// <summary>
	/// Adds a step where the instance sleeps. The duration is read from the state once, when the instance arrives. Only <c>Main</c> can wait.
	/// </summary>
	public WorkflowBlockBuilder<TState> Delay(Func<TState, TimeSpan> duration, Action<StateMachine<int, Enum>.StateConfiguration> statelessBuilder = null)
		=> Delay(duration, Adapt(statelessBuilder));

	/// <summary>Adds a step where the instance sleeps, with a Stateless callback that receives the instance.</summary>
	public WorkflowBlockBuilder<TState> Delay(
		Func<TState, TimeSpan> duration,
		Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> statelessBuilder
	) {
		// Record the step with what computes its duration
		Guard.ArgumentNotNull(duration, nameof(duration));
		var step = AddStep(WorkflowStepKind.Delay, "Delay");
		step.Duration = duration;
		step.Configure = statelessBuilder;
		return this;
	}

	/// <summary>Adds a parent step whose child steps run when the condition holds for the state.</summary>
	public WorkflowBlockBuilder<TState> If(
		Func<TState, bool> condition,
		Action<WorkflowBlockBuilder<TState>> block,
		Action<StateMachine<int, Enum>.StateConfiguration> statelessBuilder = null
	)
		=> AddParent(WorkflowStepKind.If, condition, block, Adapt(statelessBuilder));

	/// <summary>Adds a parent step whose child steps run when the condition holds, with a Stateless callback that receives the instance.</summary>
	public WorkflowBlockBuilder<TState> If(
		Func<TState, bool> condition,
		Action<WorkflowBlockBuilder<TState>> block,
		Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> statelessBuilder
	)
		=> AddParent(WorkflowStepKind.If, condition, block, statelessBuilder);

	/// <summary>
	/// Adds a parent step whose child steps run for as long as the condition holds for the state. The condition is tested at the top of every
	/// pass, and again after every trigger block while the instance is inside the loop.
	/// </summary>
	public WorkflowBlockBuilder<TState> While(
		Func<TState, bool> condition,
		Action<WorkflowBlockBuilder<TState>> block,
		Action<StateMachine<int, Enum>.StateConfiguration> statelessBuilder = null
	)
		=> AddParent(WorkflowStepKind.While, condition, block, Adapt(statelessBuilder));

	/// <summary>Adds a parent step whose child steps run for as long as the condition holds, with a Stateless callback that receives the instance.</summary>
	public WorkflowBlockBuilder<TState> While(
		Func<TState, bool> condition,
		Action<WorkflowBlockBuilder<TState>> block,
		Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> statelessBuilder
	)
		=> AddParent(WorkflowStepKind.While, condition, block, statelessBuilder);

	/// <summary>Adds a step that runs a command's block to its end and then moves on.</summary>
	public WorkflowBlockBuilder<TState> Call(string label, Action<StateMachine<int, Enum>.StateConfiguration> statelessBuilder = null)
		=> Call(label, Adapt(statelessBuilder));

	/// <summary>Adds a step that runs a command's block to its end and then moves on, with a Stateless callback that receives the instance.</summary>
	public WorkflowBlockBuilder<TState> Call(string label, Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> statelessBuilder) {
		// The command's name is a string label, which its first mention reserves
		Guard.ArgumentNotNullOrWhitespace(label, nameof(label));
		var step = AddStep(WorkflowStepKind.Call, $"Call {label}");
		step.Label = label;
		step.Configure = statelessBuilder;
		_numbering.LabelOf(label);
		return this;
	}

	/// <summary>Places a string label. It is a pass-through step, so a jump to it moves at once to the step that follows.</summary>
	public WorkflowBlockBuilder<TState> Label(string label) {
		// The label's step takes the number its first mention reserved
		Guard.ArgumentNotNullOrWhitespace(label, nameof(label));
		AddStep(WorkflowStepKind.Label, label, _numbering.LabelOf(label)).Label = label;
		return this;
	}

	/// <summary>Jumps to a string label placed in the same block.</summary>
	public WorkflowBlockBuilder<TState> GoTo(string label) {
		// The jump is a pass-through step of its own, whose only way on is the label
		Guard.ArgumentNotNullOrWhitespace(label, nameof(label));
		AddStep(WorkflowStepKind.GoTo, $"GoTo {label}").Label = label;
		_numbering.LabelOf(label);
		return this;
	}

	/// <summary>Jumps to a string label placed in the same block when the condition holds for the state, and moves on otherwise.</summary>
	public WorkflowBlockBuilder<TState> GoToIf(Func<TState, bool> condition, string label) {
		// The jump is a pass-through step of its own, which leads to the label or to the step that follows
		Guard.ArgumentNotNull(condition, nameof(condition));
		Guard.ArgumentNotNullOrWhitespace(label, nameof(label));
		var step = AddStep(WorkflowStepKind.GoToIf, $"GoToIf {label}");
		step.Label = label;
		step.Condition = condition;
		_numbering.LabelOf(label);
		return this;
	}

	/// <summary>
	/// Gives the number behind a string label, for a Stateless call such as <c>Permit(trigger, LabelOf("Renewed"))</c>. The first mention of
	/// a label reserves its number, so the label can be placed later.
	/// </summary>
	public int LabelOf(string label) => _numbering.LabelOf(label);

	// Adapts a Stateless callback that takes the step's configuration to the form that also receives the instance.
	private static Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> Adapt(Action<StateMachine<int, Enum>.StateConfiguration> statelessBuilder)
		=> statelessBuilder == null ? null : (configuration, _) => statelessBuilder(configuration);

	// Adds an Execute step over a method that has been adapted to the one shape the engine runs.
	private WorkflowBlockBuilder<TState> AddExecute(
		Func<TState, ValueTask<StepResult>> method,
		Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> statelessBuilder,
		string expression
	) {
		// A method group names the step by its method. A lambda has no name of its own, so the verb names it.
		var candidate = (expression ?? string.Empty).Substring((expression ?? string.Empty).LastIndexOf('.') + 1).Trim();
		var name = candidate.Length > 0 && candidate.All(character => char.IsLetterOrDigit(character) || character == '_') ? candidate : "Execute";

		// Record the step with its method
		var step = AddStep(WorkflowStepKind.Execute, name);
		step.Method = method;
		step.Configure = statelessBuilder;
		return this;
	}

	// Adds an If or a While step and, beneath it, the steps its block callback adds.
	private WorkflowBlockBuilder<TState> AddParent(
		WorkflowStepKind kind,
		Func<TState, bool> condition,
		Action<WorkflowBlockBuilder<TState>> block,
		Action<StateMachine<int, Enum>.StateConfiguration, WorkflowInstance<TState>> statelessBuilder
	) {
		// The parent takes its number before its children, so the numbers follow the order the workflow is written in
		Guard.ArgumentNotNull(condition, nameof(condition));
		Guard.ArgumentNotNull(block, nameof(block));
		var parent = AddStep(kind, kind.ToString());
		parent.Condition = condition;
		parent.Configure = statelessBuilder;

		// The children are added through a builder of their own, which shares the numbering
		var children = new WorkflowBlockBuilder<TState>(_numbering, parent);
		block(children);
		parent.Children = children.Steps;
		return this;
	}

	// Adds a step of the given kind under the next number, or under the number a string label reserved.
	private WorkflowStep<TState> AddStep(WorkflowStepKind kind, string name, int? number = null) {
		var step = new WorkflowStep<TState> {
			Number = number ?? _numbering.Next(),
			Kind = kind,
			Name = name,
			Parent = _parent
		};
		_steps.Add(step);
		return step;
	}
}
