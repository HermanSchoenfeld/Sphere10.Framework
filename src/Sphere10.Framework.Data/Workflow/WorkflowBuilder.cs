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
using Stateless.Reflection;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>The entry point of the workflow builder. <see cref="CreateBuilder{TState}"/> starts the definition of a workflow.</summary>
public static class WorkflowBuilder {

	/// <summary>The number of the workflow itself, which is the root step that contains every other step.</summary>
	public const int RootStep = 0;

	/// <summary>The number that stands for the end of whichever block a machine is running. A step that moves there ends its block.</summary>
	public const int EndStep = -1;

	/// <summary>Starts the definition of a workflow whose steps share a state of the given class.</summary>
	public static WorkflowBuilder<TState> CreateBuilder<TState>()
		where TState : class
		=> new();
}

/// <summary>
/// Defines a workflow as blocks of steps over one shared state object: exactly one <c>Main</c>, any number of commands and one block per
/// trigger. <see cref="Build"/> checks the workflow and returns its definition, which serves every instance.
/// </summary>
/// <remarks>
/// The builder builds atop the Stateless builder. Every step is a state of a <c>StateMachine&lt;int, Enum&gt;</c>, numbered from a counter
/// in the order the workflow is written, and every verb is a few Stateless calls on that state. A string label is a proxy for a number, and
/// a workflow never writes a number itself.
/// </remarks>
/// <typeparam name="TState">The class of the state every step, condition and delay receives.</typeparam>
public sealed class WorkflowBuilder<TState>
	where TState : class {
	private readonly WorkflowStepNumbering _numbering = new();
	private readonly List<WorkflowBlock<TState>> _blocks = new();
	private string _name;
	private int _version = 1;
	private int _historyLimit = 50;
	private Func<Exception, WorkflowErrorAction> _onError;

	/// <summary>Creates an empty builder. <see cref="WorkflowBuilder.CreateBuilder{TState}"/> is the public way to one.</summary>
	internal WorkflowBuilder() {
	}

	/// <summary>Sets the workflow's name, which is stored with every instance and identifies the workflow to the orchestrator.</summary>
	public WorkflowBuilder<TState> WithName(string name) {
		Guard.ArgumentNotNullOrWhitespace(name, nameof(name));
		_name = name;
		return this;
	}

	/// <summary>
	/// Sets the workflow's version, which is stored with every instance. A change to the steps of a workflow that has live instances gets a
	/// new version, and the previous definition stays added until its instances finish. The default is 1.
	/// </summary>
	public WorkflowBuilder<TState> WithVersion(int version) {
		Guard.ArgumentGTE(version, 1, nameof(version));
		_version = version;
		return this;
	}

	/// <summary>Sets how many history records an instance keeps, oldest dropped first. The default is 50, and 0 keeps none.</summary>
	public WorkflowBuilder<TState> WithHistoryLimit(int records) {
		Guard.ArgumentNotNegative(records, nameof(records));
		_historyLimit = records;
		return this;
	}

	/// <summary>Defines the workflow's own steps. An instance starts at the first and ends after the last. A workflow has exactly one.</summary>
	public WorkflowBuilder<TState> Main(Action<WorkflowBlockBuilder<TState>> block) {
		Guard.ArgumentNotNull(block, nameof(block));
		Guard.Ensure(_blocks.All(existing => existing.Kind != WorkflowBlockKind.Main), "A workflow has exactly one Main block");
		return AddBlock(WorkflowBlockKind.Main, null, null, block);
	}

	/// <summary>
	/// Declares a named block of steps for <c>Call</c>. It runs to its end inside the transaction of whatever called it, so it cannot wait.
	/// </summary>
	public WorkflowBuilder<TState> Command(string label, Action<WorkflowBlockBuilder<TState>> block) {
		Guard.ArgumentNotNullOrWhitespace(label, nameof(label));
		Guard.ArgumentNotNull(block, nameof(block));
		return AddBlock(WorkflowBlockKind.Command, label, null, block);
	}

	/// <summary>
	/// Defines what happens when a trigger is fired at an active instance. The block runs to its end inside one transaction and the instance
	/// stays at the step it was at, unless a <c>While</c> around that step no longer holds afterwards.
	/// </summary>
	public WorkflowBuilder<TState> OnTrigger(Enum trigger, Action<WorkflowBlockBuilder<TState>> block) {
		Guard.ArgumentNotNull(trigger, nameof(trigger));
		Guard.Argument(trigger is not WorkflowTrigger, nameof(trigger), "The builder's own triggers drive the steps and cannot be a workflow's triggers");
		Guard.ArgumentNotNull(block, nameof(block));
		return AddBlock(WorkflowBlockKind.Trigger, null, trigger, block);
	}

	/// <summary>
	/// Sets the handler that decides what an instance does after a step of <c>Main</c> has thrown and its transaction has been rolled back.
	/// A workflow without a handler suspends the instance.
	/// </summary>
	public WorkflowBuilder<TState> OnError(Func<Exception, WorkflowErrorAction> handler) {
		Guard.ArgumentNotNull(handler, nameof(handler));
		_onError = handler;
		return this;
	}

	/// <summary>Checks the workflow and returns its definition.</summary>
	/// <exception cref="InvalidOperationException">The workflow breaks one of the builder's rules. The message names the rule and the step.</exception>
	public WorkflowDefinition<TState> Build() {
		// A workflow needs a name and a Main block
		Guard.Ensure(!string.IsNullOrWhiteSpace(_name), "A workflow needs a name");
		var main = _blocks.SingleOrDefault(block => block.Kind == WorkflowBlockKind.Main);
		Guard.Ensure(main != null, $"Workflow '{_name}' has no Main block");

		// Give every step its block and the step that follows it
		var steps = new List<WorkflowStep<TState>>();
		foreach (var block in _blocks)
			Link(block, block.Steps, WorkflowBuilder.EndStep, steps);

		// A block has at least one step, and so has an If or a While. A command's first step is the label of its name.
		foreach (var block in _blocks)
			Guard.Ensure(block.Steps.Length > (block.Kind == WorkflowBlockKind.Command ? 1 : 0), $"{block.Name} of workflow '{_name}' is empty");
		foreach (var parent in steps.Where(step => step.Kind is WorkflowStepKind.If or WorkflowStepKind.While))
			Guard.Ensure(parent.Children.Length > 0, $"Step {parent.Number} ({parent.Name}) of workflow '{_name}' is empty");

		// Every string label is placed exactly once
		var placed = steps.Where(step => step.Kind == WorkflowStepKind.Label).ToLookup(step => step.Label);
		foreach (var label in _numbering.Labels.Keys) {
			Guard.Ensure(placed[label].Any(), $"Label '{label}' of workflow '{_name}' is mentioned and never placed");
			Guard.Ensure(placed[label].Count() == 1, $"Label '{label}' of workflow '{_name}' is placed twice");
		}

		// A block is one transaction, so only Main can wait
		foreach (var delay in steps.Where(step => step.Kind == WorkflowStepKind.Delay))
			Guard.Ensure(
				delay.Block.Kind == WorkflowBlockKind.Main,
				$"Step {delay.Number} of workflow '{_name}' is a Delay inside {delay.Block.Name}, and only Main can wait"
			);

		// A Call runs a command, and a jump stays inside its block
		var commands = _blocks.Where(block => block.Kind == WorkflowBlockKind.Command).ToDictionary(block => block.Label);
		foreach (var call in steps.Where(step => step.Kind == WorkflowStepKind.Call))
			Guard.Ensure(commands.ContainsKey(call.Label), $"Step {call.Number} of workflow '{_name}' calls '{call.Label}', which is not a command");
		foreach (var jump in steps.Where(step => step.Kind is WorkflowStepKind.GoTo or WorkflowStepKind.GoToIf))
			Guard.Ensure(
				placed[jump.Label].Single().Block == jump.Block,
				$"Step {jump.Number} of workflow '{_name}' jumps to '{jump.Label}', which is outside {jump.Block.Name}"
			);

		// A command cannot reach itself through its calls
		var calls = steps.Where(step => step.Kind == WorkflowStepKind.Call).ToLookup(step => step.Block, step => step.Label);
		foreach (var command in commands.Values) {
			var followed = new HashSet<string>();
			var pending = new Stack<string>(calls[command]);
			while (pending.Count > 0) {
				var label = pending.Pop();
				Guard.Ensure(label != command.Label, $"Command '{command.Label}' of workflow '{_name}' reaches itself through its calls");
				if (followed.Add(label))
					foreach (var next in calls[commands[label]])
						pending.Push(next);
			}
		}

		// A trigger has one block
		foreach (var triggers in _blocks.Where(block => block.Kind == WorkflowBlockKind.Trigger).GroupBy(block => block.Trigger))
			Guard.Ensure(triggers.Count() == 1, $"Workflow '{_name}' has more than one OnTrigger block for {triggers.Key.GetType().Name}.{triggers.Key}");

		// The numbering hands out nothing further, so a callback that mentions an unknown label fails from here on
		_numbering.Seal();
		var definition = new WorkflowDefinition<TState>(
			_name,
			_version,
			_historyLimit,
			_onError,
			_blocks.ToArray(),
			steps.ToArray(),
			new Dictionary<string, int>(_numbering.Labels)
		);

		// Apply the definition to two throwaway machines, one as the verbs configure it and one with the callers' Stateless callbacks as well
		var probe = new WorkflowInstance<TState> { History = Array.Empty<WorkflowHistoryRecord>() };
		var position = WorkflowBuilder.RootStep;
		var plain = definition.CreateMachine(probe, main, () => position, value => position = value, default, false).GetInfo();
		var configured = definition.CreateMachine(probe, main, () => position, value => position = value, default, true).GetInfo();

		// A callback cannot add behaviour for the builder's own triggers, which drive the steps
		var states = configured.States.ToDictionary(state => (int)state.UnderlyingState);
		foreach (var state in plain.States) {
			var number = (int)state.UnderlyingState;
			Guard.Ensure(
				CountBuilderBehaviours(states[number]) == CountBuilderBehaviours(state),
				$"A Stateless callback of step {number} of workflow '{_name}' adds behaviour for Run, Next or GoTo, which belong to the builder"
			);
		}

		// Every step can be reached. The first steps of Main and of the trigger blocks are, and so is a label, which a step's result can name.
		var numbered = steps.ToDictionary(step => step.Number);
		var reached = new HashSet<int>();
		var unvisited = new Stack<int>(
			_blocks
				.Where(block => block.Kind != WorkflowBlockKind.Command)
				.Select(block => block.Steps[0].Number)
				.Concat(steps.Where(step => step.Kind == WorkflowStepKind.Label && !commands.ContainsKey(step.Label)).Select(step => step.Number))
		);
		while (unvisited.Count > 0) {
			// The end of a block, the workflow itself and a step seen before lead nowhere new
			var number = unvisited.Pop();
			if (number == WorkflowBuilder.EndStep || number == WorkflowBuilder.RootStep || !reached.Add(number))
				continue;

			// A callback can only lead to a step of the workflow
			Guard.Ensure(
				numbered.TryGetValue(number, out var step),
				$"A Stateless callback of workflow '{_name}' leads to step {number}, which the workflow does not have"
			);

			// A step leads where its own transitions go and where those of the parents around it go, and a Call leads into its command
			for (var state = states[number]; state != null && (int)state.UnderlyingState != WorkflowBuilder.RootStep; state = state.Superstate)
				foreach (var transition in state.FixedTransitions)
					unvisited.Push((int)transition.DestinationState.UnderlyingState);
			if (step.Kind == WorkflowStepKind.Call)
				unvisited.Push(_numbering.Labels[step.Label]);
		}
		foreach (var step in steps)
			Guard.Ensure(reached.Contains(step.Number), $"Step {step.Number} ({step.Name}) of workflow '{_name}' cannot be reached");
		return definition;
	}

	// Counts the transitions and ignored triggers a state has for the builder's own triggers.
	private static int CountBuilderBehaviours(StateInfo state)
		=> state.FixedTransitions.Count(transition => transition.Trigger.UnderlyingTrigger is WorkflowTrigger) +
		   state.DynamicTransitions.Count(transition => transition.Trigger.UnderlyingTrigger is WorkflowTrigger) +
		   state.IgnoredTriggers.Count(ignored => ignored.Trigger.UnderlyingTrigger is WorkflowTrigger);

	// Sets the block and the following step of each step in a run of siblings and, beneath them, of their children. The children of a While
	// lead back to it, and those of an If lead to the step after it.
	private static void Link(WorkflowBlock<TState> block, WorkflowStep<TState>[] siblings, int following, List<WorkflowStep<TState>> all) {
		for (var index = 0; index < siblings.Length; index++) {
			var step = siblings[index];
			step.Block = block;
			step.Following = index < siblings.Length - 1 ? siblings[index + 1].Number : following;
			all.Add(step);
			Link(block, step.Children, step.Kind == WorkflowStepKind.While ? step.Number : step.Following, all);
		}
	}

	// Records a block of the given kind with the steps its callback adds.
	private WorkflowBuilder<TState> AddBlock(WorkflowBlockKind kind, string label, Enum trigger, Action<WorkflowBlockBuilder<TState>> block) {
		// A command's name is a string label, which its first step places
		var builder = new WorkflowBlockBuilder<TState>(_numbering);
		if (kind == WorkflowBlockKind.Command)
			builder.Label(label);

		// The callback adds the block's steps
		block(builder);
		_blocks.Add(new WorkflowBlock<TState> { Kind = kind, Label = label, Trigger = trigger, Steps = builder.Steps });
		return this;
	}
}
