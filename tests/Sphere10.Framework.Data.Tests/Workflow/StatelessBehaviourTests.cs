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
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Stateless;
using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>
/// Pins the behaviours of the Stateless package that the workflow engine leans on, so an upgrade of the package that changes one of them
/// fails here and not in a workflow.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class StatelessBehaviourTests {

	/// <summary>Values of two enums that share a number are different triggers of a machine whose trigger type is Enum.</summary>
	[Test]
	public void EnumTriggerType_KeepsTheValuesOfTwoEnumsApart() {
		// A state that permits the first enum's value only
		var machine = new StateMachine<int, Enum>(1);
		machine
			.Configure(1)
			.Permit(FirstTrigger.Go, 2);

		// The second enum's value with the same number is another trigger
		Assert.That((int)FirstTrigger.Go, Is.EqualTo((int)SecondTrigger.Go));
		Assert.That(machine.CanFire(FirstTrigger.Go), Is.True);
		Assert.That(machine.CanFire(SecondTrigger.Go), Is.False);
	}

	/// <summary>A machine created over accessors keeps no position of its own and runs no entry action for the position it starts at.</summary>
	[Test]
	public async Task ExternalState_IsReadAndWrittenThroughTheAccessors() {
		// A machine over a local variable that starts at state 2
		var position = 2;
		var entered = new List<int>();
		var machine = new StateMachine<int, Enum>(() => position, value => position = value, FiringMode.Queued);
		machine
			.Configure(2)
			.OnEntry(() => entered.Add(2))
			.Permit(WorkflowTrigger.Next, 3);
		machine
			.Configure(3)
			.OnEntry(() => entered.Add(3));

		// The start runs no entry action, and a transition writes the variable
		await machine.FireAsync(WorkflowTrigger.Next);
		Assert.That(position, Is.EqualTo(3));
		Assert.That(entered, Is.EqualTo(new[] { 3 }));
	}

	/// <summary>Under queued firing a trigger fired inside an action is handled after that action has returned, within the outer fire.</summary>
	[Test]
	public async Task QueuedFiring_HandlesANestedTriggerAfterTheActionReturns() {
		// An internal action that fires the trigger which leaves its state
		var position = 1;
		var order = new List<string>();
		var machine = new StateMachine<int, Enum>(() => position, value => position = value, FiringMode.Queued);
		machine
			.Configure(1)
			.InternalTransitionAsync(WorkflowTrigger.Run, async _ => {
				await machine.FireAsync(WorkflowTrigger.Next);
				order.Add($"action returns at {position}");
			})
			.Permit(WorkflowTrigger.Next, 2);
		machine
			.Configure(2)
			.OnEntry(() => order.Add("entered 2"));

		// The outer fire completes only when the nested trigger has been handled
		await machine.FireAsync(WorkflowTrigger.Run);
		Assert.That(order, Is.EqualTo(new[] { "action returns at 1", "entered 2" }));
		Assert.That(position, Is.EqualTo(2));
	}

	/// <summary>An internal transition of a parent that is reached from a child runs its action and nothing else.</summary>
	[Test]
	public async Task InternalTransitionOnAParent_ReachedFromAChild_LeavesTheChildUntouched() {
		// A child beneath a parent that handles a trigger internally
		var position = 2;
		var events = new List<string>();
		var machine = new StateMachine<int, Enum>(() => position, value => position = value, FiringMode.Queued);
		machine.OnTransitioned(_ => events.Add("transitioned"));
		machine.OnTransitionCompleted(_ => events.Add("transition completed"));
		machine
			.Configure(1)
			.OnEntry(() => events.Add("parent entered"))
			.OnExit(() => events.Add("parent exited"))
			.InternalTransitionAsync(FirstTrigger.Go, _ => {
				events.Add("action");
				return Task.CompletedTask;
			});
		machine
			.Configure(2)
			.SubstateOf(1)
			.OnEntry(() => events.Add("child entered"))
			.OnExit(() => events.Add("child exited"));

		// Only the action runs: no entry, no exit, no transition event and no change of position
		await machine.FireAsync(FirstTrigger.Go);
		Assert.That(events, Is.EqualTo(new[] { "action" }));
		Assert.That(position, Is.EqualTo(2));
	}

	/// <summary>A child's own handling of a trigger takes precedence over its parent's.</summary>
	[Test]
	public async Task ChildHandling_TakesPrecedenceOverTheParent() {
		// Parent and child both handle the trigger internally
		var position = 2;
		var handled = new List<string>();
		var machine = new StateMachine<int, Enum>(() => position, value => position = value, FiringMode.Queued);
		machine
			.Configure(1)
			.InternalTransition(FirstTrigger.Go, _ => handled.Add("parent"));
		machine
			.Configure(2)
			.SubstateOf(1)
			.InternalTransition(FirstTrigger.Go, _ => handled.Add("child"));
		machine
			.Configure(3)
			.SubstateOf(1);

		// The child that handles the trigger answers itself, and the child that does not falls back to the parent
		await machine.FireAsync(FirstTrigger.Go);
		position = 3;
		await machine.FireAsync(FirstTrigger.Go);
		Assert.That(handled, Is.EqualTo(new[] { "child", "parent" }));
	}

	/// <summary>A guarded transition of a parent serves a child that has no handler of its own, and only while the guard holds.</summary>
	[Test]
	public void GuardedTransitionOnAParent_ServesAChildOnlyWhileTheGuardHolds() {
		// A parent whose transition is guarded on a flag
		var open = false;
		var machine = new StateMachine<int, Enum>(2);
		machine
			.Configure(1)
			.PermitIf(WorkflowTrigger.Next, 3, () => open);
		machine
			.Configure(2)
			.SubstateOf(1);

		// The child can fire the trigger only when the parent's guard holds
		Assert.That(machine.CanFire(WorkflowTrigger.Next), Is.False);
		open = true;
		Assert.That(machine.CanFire(WorkflowTrigger.Next), Is.True);
	}

	/// <summary>Entry and exit actions follow the nesting: a parent is entered once from outside and left only when a transition leaves it.</summary>
	[Test]
	public async Task EntryAndExit_FollowTheNestingOfParentAndChildren() {
		// A parent (2) with two children (3, 4) between two states outside it (1, 5), all beneath a root (0)
		var position = 1;
		var events = new List<string>();
		var machine = new StateMachine<int, Enum>(() => position, value => position = value, FiringMode.Queued);
		var goTo = machine.SetTriggerParameters<int>(WorkflowTrigger.GoTo);
		machine
			.Configure(0)
			.OnEntry(() => events.Add("enter 0"))
			.OnExit(() => events.Add("exit 0"))
			.PermitDynamic(goTo, target => target);
		foreach (var state in new[] { 1, 2, 3, 4, 5 })
			machine
				.Configure(state)
				.SubstateOf(state is 3 or 4 ? 2 : 0)
				.OnEntry(() => events.Add($"enter {state}"))
				.OnExit(() => events.Add($"exit {state}"));

		// From outside into a child: the parent is entered before the child
		await machine.FireAsync(goTo, 3);
		Assert.That(events, Is.EqualTo(new[] { "exit 1", "enter 2", "enter 3" }));

		// Between children: the parent is neither left nor entered
		events.Clear();
		await machine.FireAsync(goTo, 4);
		Assert.That(events, Is.EqualTo(new[] { "exit 3", "enter 4" }));

		// From a child to its parent: only the child is left
		events.Clear();
		await machine.FireAsync(goTo, 2);
		Assert.That(events, Is.EqualTo(new[] { "exit 4" }));

		// From the parent to a child: only the child is entered
		events.Clear();
		await machine.FireAsync(goTo, 3);
		Assert.That(events, Is.EqualTo(new[] { "enter 3" }));

		// From a child to outside: the child is left before the parent, and the root is never left
		events.Clear();
		await machine.FireAsync(goTo, 5);
		Assert.That(events, Is.EqualTo(new[] { "exit 3", "exit 2", "enter 5" }));
	}

	/// <summary>A dynamic transition on a parent takes its destination from the argument of a parameterized trigger fired at a child.</summary>
	[Test]
	public async Task PermitDynamic_OnAParent_TakesItsDestinationFromTheTriggerArgument() {
		// A root that carries the jump for every state beneath it
		var position = 1;
		var machine = new StateMachine<int, Enum>(() => position, value => position = value, FiringMode.Queued);
		var goTo = machine.SetTriggerParameters<int>(WorkflowTrigger.GoTo);
		machine
			.Configure(0)
			.PermitDynamic(goTo, target => target);
		machine
			.Configure(1)
			.SubstateOf(0);
		machine
			.Configure(7)
			.SubstateOf(0);

		// The child jumps to the number that accompanies the trigger
		await machine.FireAsync(goTo, 7);
		Assert.That(position, Is.EqualTo(7));
	}

	/// <summary>
	/// With RetainSynchronizationContext on, a machine fired under a single-thread context stays on that thread across its asynchronous
	/// actions. With it off, the machine leaves the thread.
	/// </summary>
	[TestCase(true)]
	[TestCase(false)]
	public void RetainSynchronizationContext_DecidesWhetherTheMachineStaysOnItsThread(bool retain) {
		// A machine whose actions await and record the thread they continue on, fired on a thread of its own under a single-thread context
		var threads = new List<int>();
		var thread = new Thread(() => SameThreadSynchronizationContext.Run(async () => {
			var machine = new StateMachine<int, Enum>(1, FiringMode.Queued) { RetainSynchronizationContext = retain };
			machine
				.Configure(1)
				.InternalTransitionAsync(WorkflowTrigger.Run, async _ => {
					await Task.Delay(20);
					await machine.FireAsync(WorkflowTrigger.Next);
				})
				.OnExit(() => threads.Add(Environment.CurrentManagedThreadId))
				.Permit(WorkflowTrigger.Next, 2);
			machine
				.Configure(2)
				.OnEntry(() => threads.Add(Environment.CurrentManagedThreadId));
			await machine.FireAsync(WorkflowTrigger.Run);
		}).GetAwaiter().GetResult());
		thread.Start();
		thread.Join();

		// The exit and entry actions that follow the awaited action ran on the machine's thread only when the context was retained
		Assert.That(threads, Has.Count.EqualTo(2));
		Assert.That(threads.All(id => id == thread.ManagedThreadId), Is.EqualTo(retain));
	}

	/// <summary>The machine's description lists an internal transition as a fixed transition to its own state, and ignored triggers apart.</summary>
	[Test]
	public void GetInfo_ListsInternalTransitionsAndIgnoredTriggers() {
		// A state with one of each kind of handling
		var machine = new StateMachine<int, Enum>(1);
		machine
			.Configure(1)
			.Permit(WorkflowTrigger.Next, 2)
			.InternalTransition(WorkflowTrigger.Run, _ => { })
			.Ignore(FirstTrigger.Go);

		// The description tells them apart
		var state = machine.GetInfo().States.Single(candidate => (int)candidate.UnderlyingState == 1);
		var transitions = state.FixedTransitions.Select(transition => $"{transition.Trigger.UnderlyingTrigger} to {transition.DestinationState.UnderlyingState}");
		Assert.That(transitions, Is.EquivalentTo(new[] { "Next to 2", "Run to 1" }));
		Assert.That(state.IgnoredTriggers.Select(ignored => ignored.Trigger.UnderlyingTrigger), Is.EqualTo(new Enum[] { FirstTrigger.Go }));
	}

	#region Inner Types

	/// <summary>A trigger enum whose value shares its number with <see cref="SecondTrigger"/>.</summary>
	private enum FirstTrigger {

		/// <summary>The only value.</summary>
		Go
	}

	/// <summary>A trigger enum whose value shares its number with <see cref="FirstTrigger"/>.</summary>
	private enum SecondTrigger {

		/// <summary>The only value.</summary>
		Go
	}

	#endregion
}
