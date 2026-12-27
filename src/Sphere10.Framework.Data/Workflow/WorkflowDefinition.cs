// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// A workflow as <see cref="WorkflowBuilder{TState}.Build"/> checked it: its name and version, its blocks and its numbered steps. It is
/// built once, serves every instance of the workflow and cannot be changed.
/// </summary>
/// <remarks>
/// A definition holds nothing that belongs to one instance. Each unit of work creates a Stateless machine over an instance's record and
/// applies the definition to it. <see cref="GetStepListing"/> and <see cref="ToMermaid"/> show the workflow to people.
/// </remarks>
/// <typeparam name="TState">The class of the state every step, condition and delay receives.</typeparam>
public sealed partial class WorkflowDefinition<TState> : WorkflowDefinitionBase
	where TState : class {
	private readonly WorkflowBlock<TState>[] _blocks;
	private readonly WorkflowBlock<TState> _main;
	private readonly WorkflowStep<TState>[] _written;
	private readonly WorkflowStep<TState>[] _steps;
	private readonly IReadOnlyDictionary<string, int> _labels;
	private readonly Func<Exception, WorkflowErrorAction> _onError;

	/// <summary>Creates the definition from what the builder recorded and checked.</summary>
	/// <param name="steps">Every step of every block, in the order the workflow is written.</param>
	/// <param name="labels">The lookup from string label to step number.</param>
	internal WorkflowDefinition(
		string name,
		int version,
		int historyLimit,
		Func<Exception, WorkflowErrorAction> onError,
		WorkflowBlock<TState>[] blocks,
		WorkflowStep<TState>[] steps,
		IReadOnlyDictionary<string, int> labels
	) {
		// Keep what the builder recorded
		Name = name;
		Version = version;
		HistoryLimit = historyLimit;
		_onError = onError;
		_blocks = blocks;
		_main = blocks.Single(block => block.Kind == WorkflowBlockKind.Main);
		_written = steps;
		_labels = labels;

		// Index the steps by number, with the workflow itself as step 0
		_steps = new WorkflowStep<TState>[steps.Length + 1];
		_steps[WorkflowBuilder.RootStep] = new WorkflowStep<TState> { Number = WorkflowBuilder.RootStep, Kind = WorkflowStepKind.Root, Name = name };
		foreach (var step in steps)
			_steps[step.Number] = step;

		// The fingerprint covers what decides where a stored step number leads
		var shape = string.Join(
			"\n",
			steps.Select(step => $"{step.Number}|{step.Kind}|{step.Name}|{step.Parent?.Number ?? 0}|{step.Following}|{step.Label}|{step.Block.Name}")
		);
		StepFingerprint = Hashers.Hash(CHF.SHA2_256, Encoding.UTF8.GetBytes(shape)).ToHexString(true);
	}

	/// <inheritdoc />
	public override Type StateType => typeof(TState);

	/// <inheritdoc />
	public override Enum[] Triggers => _blocks.Where(block => block.Kind == WorkflowBlockKind.Trigger).Select(block => block.Trigger).ToArray();

	/// <inheritdoc />
	public override string GetStepName(int step)
		=> step >= 0 && step < _steps.Length ? _steps[step].Name : null;

	/// <inheritdoc />
	public override string GetStepListing() {
		// Numbers are right-aligned to the widest
		var width = (_steps.Length - 1).ToString(CultureInfo.InvariantCulture).Length;
		var listing = new StringBuilder();
		foreach (var block in _blocks) {
			// A workflow that is only its Main block needs no heading
			if (_blocks.Length > 1)
				listing.AppendLine(block.Name);

			// A step is indented once per parent step around it
			foreach (var step in _written.Where(candidate => candidate.Block == block)) {
				var depth = 0;
				for (var parent = step.Parent; parent != null; parent = parent.Parent)
					depth++;
				listing.AppendLine($"{step.Number.ToString(CultureInfo.InvariantCulture).PadLeft(width)}  {new string(' ', depth * 2)}{step.Name}");
			}
		}
		return listing.ToString().TrimEnd();
	}

	/// <inheritdoc />
	public override string ToMermaid() {
		// Apply the definition to a throwaway machine and read its transitions
		var probe = new WorkflowInstance<TState> { History = Array.Empty<WorkflowHistoryRecord>() };
		var position = WorkflowBuilder.RootStep;
		var machine = CreateMachine(probe, _main, () => position, value => position = value, default, true);
		var states = machine.GetInfo().States.ToDictionary(state => (int)state.UnderlyingState);
		var chart = new StringBuilder();
		chart.AppendLine("flowchart TD");

		// Every step is a node, and a step that tests a condition is a diamond
		foreach (var step in _written) {
			var text = $"{step.Number} {step.Name}".Replace('"', '\'');
			var isDecision = step.Kind is WorkflowStepKind.If or WorkflowStepKind.While or WorkflowStepKind.GoToIf;
			chart.AppendLine(isDecision ? $"    s{step.Number}{{\"{text}\"}}" : $"    s{step.Number}[\"{text}\"]");
		}

		// Each block has a way in and an end. A command is entered through the label of its name.
		for (var index = 0; index < _blocks.Length; index++) {
			var block = _blocks[index];
			if (block.Kind == WorkflowBlockKind.Main)
				chart.AppendLine($"    start([Start]) --> s{block.Steps[0].Number}");
			if (block.Kind == WorkflowBlockKind.Trigger)
				chart.AppendLine($"    t{index}[/\"{block.Trigger.GetType().Name}.{block.Trigger}\"/] -.-> s{block.Steps[0].Number}");
			chart.AppendLine(block.Kind == WorkflowBlockKind.Main ? $"    e{index}([End])" : $"    e{index}([Return])");
		}

		// Every transition that leaves a step is an arrow, labelled with its guard and with its trigger when that is not Next
		foreach (var step in _written) {
			foreach (var transition in states[step.Number].FixedTransitions) {
				// A transition that stays at its step is the step's own handling of a trigger
				var destination = (int)transition.DestinationState.UnderlyingState;
				if (destination == step.Number)
					continue;

				// The end of a block is that block's own end node
				var target = destination == WorkflowBuilder.EndStep ? $"e{Array.IndexOf(_blocks, step.Block)}" : $"s{destination}";
				var trigger = transition.Trigger.UnderlyingTrigger is WorkflowTrigger ? null : transition.Trigger.UnderlyingTrigger.ToString();
				var guard = transition.GuardConditionsMethodDescriptions.Select(description => description.Description).FirstOrDefault();
				var text = string.Join(" ", new[] { trigger, guard }.Where(part => !string.IsNullOrEmpty(part)));
				chart.AppendLine(text.Length > 0 ? $"    s{step.Number} -- \"{text.Replace('"', '\'')}\" --> {target}" : $"    s{step.Number} --> {target}");
			}

			// A Call leads into its command and comes back
			if (step.Kind == WorkflowStepKind.Call)
				chart.AppendLine($"    s{step.Number} -.-> s{_labels[step.Label]}");
		}
		return chart.ToString().TrimEnd();
	}
}
