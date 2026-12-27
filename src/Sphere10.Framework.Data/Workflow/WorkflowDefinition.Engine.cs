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
using System.Threading.Tasks;
using Stateless;

namespace Sphere10.Framework.Data.Workflow;

// The engine: applies the definition to Stateless machines and performs the units of work on an instance's record. It knows nothing of
// storage. The orchestrator gives each unit its transaction and stores what the unit changed.
public sealed partial class WorkflowDefinition<TState> {

	/// <inheritdoc />
	internal override WorkflowInstance<TState> Start(object state, Enum startTrigger, Guid id, DateTime now) {
		// The record begins at the workflow itself and is due now. Nothing of the workflow runs here, so a start cannot fail
		// in a step and can be made from inside another workflow's step. The instance's first unit of work arrives at the first step of Main
		Guard.ArgumentNotNull(state, nameof(state));
		Guard.Argument(state is TState, nameof(state), $"Workflow '{Name}' takes a state of type {typeof(TState).Name}, not {state.GetType().Name}");
		var instance = new WorkflowInstance<TState> {
			Layout = Layout,
			ID = id,
			WorkflowName = Name,
			WorkflowVersion = Version,
			StepFingerprint = StepFingerprint,
			Step = WorkflowBuilder.RootStep,
			Status = WorkflowStatus.Active,
			StartTrigger = startTrigger != null ? $"{startTrigger.GetType().Name}.{startTrigger}" : null,
			StartedOn = now,
			UpdatedOn = now,
			DueTime = now,
			State = (TState)state,
			History = Array.Empty<WorkflowHistoryRecord>()
		};
		AddHistory(instance, WorkflowHistoryKind.Started, WorkflowBuilder.RootStep, instance.StartTrigger ?? Name, null, now);
		return instance;
	}

	/// <inheritdoc />
	internal override async Task RunAsync(IWorkflowInstance record, DateTime now) {
		// Only an instance that is on the schedule runs
		Guard.ArgumentNotNull(record, nameof(record));
		var instance = (WorkflowInstance<TState>)record;
		Guard.Ensure(instance.Status == WorkflowStatus.Active, $"Workflow instance {instance.ID} is {instance.Status} and cannot run");

		// Execute the step, then pass through the parents, labels and jumps that follow it
		var step = _steps[instance.Step];
		var machine = CreateMachine(instance, _main, () => instance.Step, value => instance.Step = value, now, true);
		await machine.FireAsync(WorkflowTrigger.Run);
		await SettleAsync(machine, instance);

		// Record the unit of work. The arrival of a new instance at its first step is already recorded as its start
		if (step.Number != WorkflowBuilder.RootStep)
			AddHistory(instance, WorkflowHistoryKind.Step, step.Number, step.Name, null, now);
		instance.UpdatedOn = now;
	}

	/// <inheritdoc />
	internal override async Task<bool> FireTriggerAsync(IWorkflowInstance record, Enum trigger, DateTime now) {
		// The builder's own triggers drive the steps and are never fired from outside
		Guard.ArgumentNotNull(record, nameof(record));
		var instance = (WorkflowInstance<TState>)record;
		Guard.ArgumentNotNull(trigger, nameof(trigger));
		Guard.Argument(trigger is not WorkflowTrigger, nameof(trigger), "The builder's own triggers cannot be fired at a workflow");

		// A trigger happens to an active workflow, at a step that accepts it
		if (instance.Status != WorkflowStatus.Active)
			return false;
		var step = _steps[instance.Step];
		var machine = CreateMachine(instance, _main, () => instance.Step, value => instance.Step = value, now, true);
		if (!machine.CanFire(trigger))
			return false;

		// Handle the trigger, then pass through what follows when it moved the instance
		await machine.FireAsync(trigger);
		await SettleAsync(machine, instance);

		// Record the unit of work
		AddHistory(instance, WorkflowHistoryKind.Trigger, step.Number, $"{trigger.GetType().Name}.{trigger}", null, now);
		instance.UpdatedOn = now;
		return true;
	}

	/// <inheritdoc />
	internal override void ApplyError(IWorkflowInstance record, Exception error, DateTime now) {
		// Ask the workflow what its instance does next
		Guard.ArgumentNotNull(record, nameof(record));
		Guard.ArgumentNotNull(error, nameof(error));
		var instance = (WorkflowInstance<TState>)record;
		var action = _onError?.Invoke(error) ?? WorkflowErrorAction.Suspend;
		instance.Attempt++;
		switch (action.Kind) {
			case WorkflowErrorActionKind.Suspend:
				instance.Status = WorkflowStatus.Suspended;
				instance.DueTime = null;
				break;
			case WorkflowErrorActionKind.RetryAfter:
				instance.DueTime = now + action.Interval;
				break;
			case WorkflowErrorActionKind.Terminate:
				instance.Status = WorkflowStatus.Terminated;
				instance.DueTime = null;
				break;
		}

		// Record the unit of work with the error and what caused it, because an error that wraps another often says nothing by itself
		var step = _steps[instance.Step];
		var causes = string.Join(", caused by ", error.FlattenedExceptionList().Select(cause => $"{cause.GetType().Name}: {cause.Message}"));
		AddHistory(instance, WorkflowHistoryKind.Error, step.Number, step.Name, $"{causes} ({action.Kind})", now);
		instance.UpdatedOn = now;
	}

	/// <inheritdoc />
	internal override void Resume(IWorkflowInstance record, DateTime now) {
		// Only a suspended instance is resumed
		Guard.ArgumentNotNull(record, nameof(record));
		var instance = (WorkflowInstance<TState>)record;
		Guard.Ensure(instance.Status == WorkflowStatus.Suspended, $"Workflow instance {instance.ID} is {instance.Status} and cannot be resumed");
		instance.Status = WorkflowStatus.Active;
		instance.DueTime = now;

		// Record the unit of work
		var step = _steps[instance.Step];
		AddHistory(instance, WorkflowHistoryKind.Resumed, step.Number, step.Name, null, now);
		instance.UpdatedOn = now;
	}

	/// <summary>
	/// Creates a Stateless machine whose position is read and written through the given accessors, and applies the definition to it: first
	/// the Stateless calls of every verb, then the callers' <c>statelessBuilder</c> callbacks.
	/// </summary>
	/// <param name="instance">The record whose state the steps receive, and whose due time a machine over <c>Main</c> sets.</param>
	/// <param name="block">The block the machine enters from the root step. A machine over <c>Main</c> also handles the workflow's triggers.</param>
	/// <param name="now">The UTC time of the unit of work the machine serves.</param>
	/// <param name="applyCallbacks">False to leave the callers' callbacks out, which <c>Build</c> uses to tell their calls from the verbs'.</param>
	internal StateMachine<int, Enum> CreateMachine(
		WorkflowInstance<TState> instance,
		WorkflowBlock<TState> block,
		Func<int> getStep,
		Action<int> setStep,
		DateTime now,
		bool applyCallbacks
	) {
		// The machine keeps no position of its own. Queued firing lets a step's action fire the trigger that leaves the step.
		var machine = new StateMachine<int, Enum>(getStep, setStep, FiringMode.Queued) { RetainSynchronizationContext = true };
		var goTo = machine.SetTriggerParameters<int>(WorkflowTrigger.GoTo);
		var isMain = block.Kind == WorkflowBlockKind.Main;

		// The workflow itself is the root step. Its Run enters the block the machine runs, and it carries the jump every step can take.
		var root = machine
			.Configure(WorkflowBuilder.RootStep)
			.InternalTransitionAsync(WorkflowTrigger.Run, _ => machine.FireAsync(WorkflowTrigger.Next))
			.PermitIf(WorkflowTrigger.Next, block.Steps[0].Number, () => getStep() == WorkflowBuilder.RootStep)
			.PermitDynamic(goTo, target => target);
		machine
			.Configure(WorkflowBuilder.EndStep)
			.SubstateOf(WorkflowBuilder.RootStep);

		// A trigger is something that happens to the workflow, so the root step handles it without leaving the step the instance is at
		if (isMain)
			foreach (var triggerBlock in _blocks.Where(candidate => candidate.Kind == WorkflowBlockKind.Trigger))
				root.InternalTransitionAsync(triggerBlock.Trigger, async _ => {
					// The trigger's block runs to its end on a machine of its own
					await RunBlockAsync(instance, triggerBlock, now);

					// A While holds only while its condition does. The outermost one around the instance that no longer holds is left at once.
					var loops = new List<WorkflowStep<TState>>();
					for (var parent = _steps[getStep()].Parent; parent != null; parent = parent.Parent)
						if (parent.Kind == WorkflowStepKind.While)
							loops.Insert(0, parent);
					var ended = loops.FirstOrDefault(loop => !loop.Condition(instance.State));
					if (ended != null)
						await machine.FireAsync(goTo, ended.Following);
				});

		// An instance that arrives at a step of Main is due at once. The entry of a Delay then sets its wake time.
		if (isMain)
			machine.OnTransitioned(_ => {
				instance.Attempt = 0;
				instance.DueTime = now;
			});

		// Every step is a state beneath its parent, with the Stateless calls of its verb
		foreach (var step in _written) {
			var configuration = machine
				.Configure(step.Number)
				.SubstateOf(step.Parent?.Number ?? WorkflowBuilder.RootStep);
			switch (step.Kind) {
				// Run executes the method, whose result says how the step is left
				case WorkflowStepKind.Execute:
					configuration
						.InternalTransitionAsync(WorkflowTrigger.Run, async _ => {
							var result = await step.Method(instance.State) ?? StepResult.Next;
							switch (result.Kind) {
								case StepResultKind.Next:
									await machine.FireAsync(WorkflowTrigger.Next);
									break;
								case StepResultKind.GoTo:
									Guard.Ensure(
										_labels.TryGetValue(result.Label, out var target) && _steps[target].Block == step.Block,
										$"Step {step.Number} ({step.Name}) of workflow '{Name}' jumps to '{result.Label}', which is not a label of {step.Block.Name}"
									);
									await machine.FireAsync(goTo, target);
									break;
								case StepResultKind.Complete:
									await machine.FireAsync(goTo, WorkflowBuilder.EndStep);
									break;
								case StepResultKind.RunAgain:
									Guard.Ensure(isMain, $"Step {step.Number} ({step.Name}) of workflow '{Name}' asked to run again, which only a step of Main can do");
									instance.DueTime = result.Time ?? now + result.Delay.GetValueOrDefault();
									break;
							}
						})
						.Permit(WorkflowTrigger.Next, step.Following);
					break;

				// Arrival stores the wake time in the instance's record. Run moves on once that time has come and rests otherwise.
				case WorkflowStepKind.Delay:
					configuration
						.OnEntry(() => instance.DueTime = now + step.Duration(instance.State))
						.InternalTransitionAsync(WorkflowTrigger.Run, _ => now >= instance.DueTime ? machine.FireAsync(WorkflowTrigger.Next) : Task.CompletedTask)
						.Permit(WorkflowTrigger.Next, step.Following);
					break;

				// Run tests the condition, and Next leads into the children or past them. The last child of a While leads back here.
				case WorkflowStepKind.If:
				case WorkflowStepKind.While:
					configuration
						.InternalTransitionAsync(WorkflowTrigger.Run, _ => machine.FireAsync(WorkflowTrigger.Next))
						.PermitIf(WorkflowTrigger.Next, step.Children[0].Number, () => step.Condition(instance.State), "yes")
						.PermitIf(WorkflowTrigger.Next, step.Following, () => !step.Condition(instance.State), "no");
					break;

				// A label is passed through
				case WorkflowStepKind.Label:
					configuration
						.InternalTransitionAsync(WorkflowTrigger.Run, _ => machine.FireAsync(WorkflowTrigger.Next))
						.Permit(WorkflowTrigger.Next, step.Following);
					break;

				// The only way on is the label
				case WorkflowStepKind.GoTo:
					configuration
						.InternalTransitionAsync(WorkflowTrigger.Run, _ => machine.FireAsync(WorkflowTrigger.Next))
						.Permit(WorkflowTrigger.Next, _labels[step.Label]);
					break;

				// Next leads to the label when the condition holds and to the step that follows otherwise
				case WorkflowStepKind.GoToIf:
					configuration
						.InternalTransitionAsync(WorkflowTrigger.Run, _ => machine.FireAsync(WorkflowTrigger.Next))
						.PermitIf(WorkflowTrigger.Next, _labels[step.Label], () => step.Condition(instance.State), "yes")
						.PermitIf(WorkflowTrigger.Next, step.Following, () => !step.Condition(instance.State), "no");
					break;

				// Run executes the command's block to its end on a machine of its own, and then moves on
				case WorkflowStepKind.Call:
					configuration
						.InternalTransitionAsync(WorkflowTrigger.Run, async _ => {
							await RunBlockAsync(instance, _steps[_labels[step.Label]].Block, now);
							await machine.FireAsync(WorkflowTrigger.Next);
						})
						.Permit(WorkflowTrigger.Next, step.Following);
					break;
			}

			// The caller's Stateless calls come after the verb's own
			if (applyCallbacks)
				step.Configure?.Invoke(configuration, instance);
		}
		return machine;
	}

	// Runs a command's or a trigger's block from its first step to its end. A block starts and finishes inside one unit of work, so the
	// position of its machine is a local variable and is never stored.
	private async Task RunBlockAsync(WorkflowInstance<TState> instance, WorkflowBlock<TState> block, DateTime now) {
		var position = WorkflowBuilder.RootStep;
		var machine = CreateMachine(instance, block, () => position, value => position = value, now, true);
		while (position != WorkflowBuilder.EndStep)
			await machine.FireAsync(WorkflowTrigger.Run);
	}

	// Moves a machine over Main on until the instance rests at a method step, a Call or a Delay, or has reached the end of Main. Parents,
	// labels and jumps are passed through, so none of them is ever a stored position.
	private async Task SettleAsync(StateMachine<int, Enum> machine, WorkflowInstance<TState> instance) {
		// Pass through every step the instance cannot rest at
		while (instance.Step != WorkflowBuilder.EndStep && _steps[instance.Step].IsPassThrough)
			await machine.FireAsync(WorkflowTrigger.Run);

		// An instance at the end of Main has completed and is never due again
		if (instance.Step == WorkflowBuilder.EndStep) {
			instance.Status = WorkflowStatus.Completed;
			instance.DueTime = null;
		}
	}

	// Adds a record to the instance's history and drops the oldest records beyond the workflow's limit.
	private void AddHistory(WorkflowInstance<TState> instance, WorkflowHistoryKind kind, int step, string name, string detail, DateTime now) {
		var record = new WorkflowHistoryRecord { Time = now, Kind = kind, Step = step, Name = name, Detail = detail };
		instance.History = (instance.History ?? Array.Empty<WorkflowHistoryRecord>()).Append(record).TakeLast(HistoryLimit).ToArray();
	}
}
