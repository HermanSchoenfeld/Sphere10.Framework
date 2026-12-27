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
using NUnit.Framework;
using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>Tests the unit of work of a trigger: its block, the While rule and a step's own handling of a trigger.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class WorkflowTriggerTests {
	private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	/// <summary>A trigger runs its block, and the instance is afterwards where it was: same step, same due time, no entry or exit hook.</summary>
	[Test]
	public async Task FireTrigger_RunsItsBlock_AndTheInstanceStaysWhereItWas() {
		// An instance that sleeps in a delay of an hour
		var hooks = new List<string>();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Stays")
			.Main(main => main
				.Execute(state => state.Log.Add("A"))
				.Delay(
					state => state.Wait,
					configuration => configuration
						.OnEntry(() => hooks.Add("enter"))
						.OnExit(() => hooks.Add("exit"))
				)
				.Execute(state => state.Log.Add("B"))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => state.Log.Add("poked"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState { Wait = TimeSpan.FromHours(1) }, null, Start);
		await definition.RunAsync(instance, Start);

		// Fire the trigger ten minutes into the delay
		var accepted = await definition.FireTriggerAsync(instance, TestTrigger.Poke, Start.AddMinutes(10));
		Assert.That(accepted, Is.True);
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "A", "poked" }));
		Assert.That(instance.Step, Is.EqualTo(2));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddHours(1)));
		Assert.That(hooks, Is.EqualTo(new[] { "enter" }));

		// The unit of work is in the history under the trigger's name
		Assert.That(instance.History.Last().Kind, Is.EqualTo(WorkflowHistoryKind.Trigger));
		Assert.That(instance.History.Last().Name, Is.EqualTo("TestTrigger.Poke"));
		Assert.That(instance.History.Last().Step, Is.EqualTo(2));
		Assert.That(instance.UpdatedOn, Is.EqualTo(Start.AddMinutes(10)));
	}

	/// <summary>A trigger that nothing accepts at the step the instance is at is refused and changes nothing.</summary>
	[Test]
	public async Task FireTrigger_ThatNothingAccepts_IsRefused() {
		// An instance of a workflow that knows one trigger
		var definition = Poked().Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);

		// Another trigger is refused
		var accepted = await definition.FireTriggerAsync(instance, TestTrigger.Unknown, Start.AddMinutes(1));
		Assert.That(accepted, Is.False);
		Assert.That(instance.History.Select(record => record.Kind), Is.EqualTo(new[] { WorkflowHistoryKind.Started }));
		Assert.That(instance.UpdatedOn, Is.EqualTo(Start));
	}

	/// <summary>A trigger happens to an active workflow, so a suspended or a completed instance refuses it.</summary>
	[TestCase(true)]
	[TestCase(false)]
	public async Task FireTrigger_AtAnInstanceThatIsNotActive_IsRefused(bool suspended) {
		// An instance that was suspended at its step or has run to its end
		var definition = Poked().Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		if (suspended)
			definition.ApplyError(instance, new FormatException("broken"), Start);
		else
			await definition.RunWhileDueAsync(instance, Start);
		var steps = instance.State.Log.Count;

		// The trigger's block does not run
		var accepted = await definition.FireTriggerAsync(instance, TestTrigger.Poke, Start);
		Assert.That(accepted, Is.False);
		Assert.That(instance.State.Log, Has.Count.EqualTo(steps));
	}

	/// <summary>The builder's own triggers drive the steps and cannot be fired at a workflow.</summary>
	[Test]
	public async Task FireTrigger_WithOneOfTheBuildersTriggers_Throws() {
		var definition = Poked().Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		Assert.That(() => definition.FireTriggerAsync(instance, WorkflowTrigger.Next, Start), Throws.ArgumentException);
		Assert.That(instance.Step, Is.EqualTo(1));
	}

	/// <summary>A trigger block that throws lets its exception out to whoever fired the trigger.</summary>
	[Test]
	public async Task FireTrigger_WhenItsBlockThrows_LetsTheExceptionOut() {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Throws")
			.Main(main => main
				.Execute(state => state.Log.Add("A"))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => {
					if (!state.Active)
						throw new FormatException("broken");
				})
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		Assert.That(() => definition.FireTriggerAsync(instance, TestTrigger.Poke, Start), Throws.TypeOf<FormatException>());
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Active));
	}

	/// <summary>A trigger block runs its conditions, loops, jumps and calls to its end inside the one unit of work.</summary>
	[Test]
	public async Task FireTrigger_RunsTheWholeBlockInOneUnit() {
		// A trigger block with a loop, a call, a conditional jump and a step that ends the block early
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("WholeBlock")
			.Main(main => main
				.Execute(state => state.Log.Add("A"))
			)
			.Command("Note", command => command
				.Execute(state => state.Log.Add($"note {state.Count}"))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.While(state => state.Count < 2, loop => loop
					.Execute(state => state.Count++)
					.Call("Note")
				)
				.GoToIf(state => state.Active, "Active")
				.Execute(state => StepResult.Complete)
				.Label("Active")
				.Execute(state => state.Log.Add("active"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);

		// With the flag off the block ends at the step that completes it, and with the flag on it jumps past that step
		await definition.FireTriggerAsync(instance, TestTrigger.Poke, Start);
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "note 1", "note 2" }));
		instance.State.Active = true;
		await definition.FireTriggerAsync(instance, TestTrigger.Poke, Start);
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "note 1", "note 2", "active" }));
		Assert.That(instance.Step, Is.EqualTo(1));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Active));
	}

	/// <summary>
	/// A While holds only while its condition does. A trigger block that ends the condition moves the instance out of the loop at once: the
	/// pending delay is dropped and the step after the loop is due now.
	/// </summary>
	[Test]
	public async Task FireTrigger_ThatEndsAWhile_LeavesTheLoopAtOnce() {
		// An instance that sleeps for thirty days inside a loop
		var definition = Looping().Build();
		var instance = await definition.StartAndArriveAsync(new TestState { Active = true, Wait = TimeSpan.FromDays(30) }, null, Start);
		Assert.That(instance.Step, Is.EqualTo(2));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddDays(30)));

		// The trigger's block ends the loop's condition a day later
		var accepted = await definition.FireTriggerAsync(instance, TestTrigger.Stop, Start.AddDays(1));
		Assert.That(accepted, Is.True);
		Assert.That(instance.Step, Is.EqualTo(4));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddDays(1)));

		// The step after the loop runs next, and nothing inside the loop ran
		await definition.RunWhileDueAsync(instance, Start.AddDays(1));
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "after" }));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
	}

	/// <summary>A trigger block that leaves the condition of the While as it was leaves the instance in the loop, asleep until its time.</summary>
	[Test]
	public async Task FireTrigger_ThatLeavesAWhileHolding_KeepsTheInstanceInTheLoop() {
		var definition = Looping().Build();
		var instance = await definition.StartAndArriveAsync(new TestState { Active = true, Wait = TimeSpan.FromDays(30) }, null, Start);
		await definition.FireTriggerAsync(instance, TestTrigger.Poke, Start.AddDays(1));
		Assert.That(instance.Step, Is.EqualTo(2));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddDays(30)));
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "poked" }));
	}

	/// <summary>A While that is the last step of Main and ends through a trigger completes the instance in the trigger's unit of work.</summary>
	[Test]
	public async Task FireTrigger_ThatEndsAWhileAtTheEndOfMain_CompletesTheInstance() {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("LoopAtTheEnd")
			.Main(main => main
				.While(state => state.Active, loop => loop
					.Delay(state => state.Wait)
				)
			)
			.OnTrigger(TestTrigger.Stop, trigger => trigger
				.Execute(state => state.Active = false)
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState { Active = true, Wait = TimeSpan.FromDays(30) }, null, Start);
		await definition.FireTriggerAsync(instance, TestTrigger.Stop, Start.AddDays(1));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
		Assert.That(instance.DueTime, Is.Null);
	}

	/// <summary>
	/// After a trigger block every While around the instance is tested from the outermost inwards, and the instance leaves the first one
	/// that no longer holds.
	/// </summary>
	[TestCase(TestTrigger.Stop, 5, "after")]
	[TestCase(TestTrigger.Poke, 4, "between,after")]
	public async Task FireTrigger_InNestedWhiles_LeavesTheOutermostThatNoLongerHolds(TestTrigger trigger, int expectedStep, string expectedLog) {
		// An instance that sleeps inside two loops. Stop ends both loops and Poke ends the inner one only.
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Nested")
			.Main(main => main
				.While(state => state.Active, outer => outer
					.While(state => state.Count == 0, inner => inner
						.Delay(state => state.Wait)
					)
					.Execute(state => {
						state.Log.Add("between");
						state.Active = false;
					})
				)
				.Execute(state => state.Log.Add("after"))
			)
			.OnTrigger(TestTrigger.Stop, block => block
				.Execute(state => state.Active = false)
				.Execute(state => state.Count = 1)
			)
			.OnTrigger(TestTrigger.Poke, block => block
				.Execute(state => state.Count = 1)
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState { Active = true, Wait = TimeSpan.FromDays(30) }, null, Start);
		Assert.That(instance.Step, Is.EqualTo(3));

		// The instance lands at the step that follows the loop it left, due at once
		await definition.FireTriggerAsync(instance, trigger, Start.AddDays(1));
		Assert.That(instance.Step, Is.EqualTo(expectedStep));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddDays(1)));
		await definition.RunWhileDueAsync(instance, Start.AddDays(1));
		Assert.That(string.Join(",", instance.State.Log), Is.EqualTo(expectedLog));
	}

	/// <summary>A step that ignores a trigger accepts and drops it there, in place of the workflow's block for it.</summary>
	[Test]
	public async Task Ignore_AtAStep_DropsTheTriggerThere() {
		// The first step ignores the trigger and the second does not
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Ignores")
			.Main(main => main
				.Execute(state => state.Count++, configuration => configuration.Ignore(TestTrigger.Poke))
				.Execute(state => state.Count++)
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => state.Log.Add("poked"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);

		// At the first step the trigger is accepted and nothing runs
		Assert.That(await definition.FireTriggerAsync(instance, TestTrigger.Poke, Start), Is.True);
		Assert.That(instance.State.Log, Is.Empty);

		// At the second step the workflow's block runs
		await definition.RunAsync(instance, Start);
		Assert.That(await definition.FireTriggerAsync(instance, TestTrigger.Poke, Start), Is.True);
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "poked" }));
	}

	/// <summary>A step that permits a trigger moves the instance to another step for good, in place of the workflow's block for it.</summary>
	[Test]
	public async Task Permit_AtAStep_MovesTheInstanceForGood() {
		// The first step leads to a label when the trigger arrives there
		var hooks = new List<string>();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Permits")
			.Main(main => main
				.Execute(
					state => state.Log.Add("A"),
					configuration => configuration
						.Permit(TestTrigger.Stop, main.LabelOf("Out"))
						.OnExit(transition => hooks.Add($"exit by {transition.Trigger} to {transition.Destination}"))
				)
				.Execute(state => state.Log.Add("B"))
				.Label("Out")
				.Execute(state => state.Log.Add("C"))
			)
			.OnTrigger(TestTrigger.Stop, trigger => trigger
				.Execute(state => state.Log.Add("block"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);

		// The trigger moves the instance past the label, which is passed through, and the step it arrives at is due at once
		Assert.That(await definition.FireTriggerAsync(instance, TestTrigger.Stop, Start.AddMinutes(5)), Is.True);
		Assert.That(instance.Step, Is.EqualTo(4));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddMinutes(5)));
		Assert.That(hooks, Is.EqualTo(new[] { "exit by Stop to 3" }));

		// Only the step after the label runs
		await definition.RunWhileDueAsync(instance, Start.AddMinutes(5));
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "C" }));
	}

	/// <summary>What a While permits applies at every one of its children.</summary>
	[Test]
	public async Task Permit_OnAWhile_AppliesAtEveryChildStep() {
		// A loop that a trigger leaves from whichever child the instance is at
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("PermitsOnAParent")
			.Main(main => main
				.While(
					state => state.Active,
					loop => loop
						.Delay(state => state.Wait)
						.Execute(state => state.Log.Add("pass")),
					configuration => configuration.Permit(TestTrigger.Stop, main.LabelOf("Out"))
				)
				.Execute(state => state.Log.Add("skipped"))
				.Label("Out")
				.Execute(state => state.Log.Add("out"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState { Active = true, Wait = TimeSpan.FromDays(1) }, null, Start);
		Assert.That(instance.Step, Is.EqualTo(2));

		// The trigger arrives while the instance sleeps in the loop's delay
		Assert.That(await definition.FireTriggerAsync(instance, TestTrigger.Stop, Start), Is.True);
		await definition.RunWhileDueAsync(instance, Start);
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "out" }));
	}

	/// <summary>A step that handles a trigger with an internal transition runs that action in place of the workflow's block.</summary>
	[Test]
	public async Task InternalTransition_AtAStep_ReplacesTheWorkflowsBlock() {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Internal")
			.Main(main => main
				.Execute(
					state => state.Count++,
					(configuration, instance) => configuration.InternalTransition(TestTrigger.Poke, _ => instance.State.Log.Add("step"))
				)
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => state.Log.Add("block"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		Assert.That(await definition.FireTriggerAsync(instance, TestTrigger.Poke, Start), Is.True);
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "step" }));
		Assert.That(instance.Step, Is.EqualTo(1));
	}

	// A workflow of one step with a block for the Poke trigger.
	private static WorkflowBuilder<TestState> Poked()
		=> WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Poked")
			.Main(main => main
				.Execute(state => state.Log.Add("A"))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => state.Log.Add("poked"))
			);

	// A workflow that sleeps in a loop for as long as its state is active. Stop ends the condition and Poke leaves it alone.
	private static WorkflowBuilder<TestState> Looping()
		=> WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Looping")
			.Main(main => main
				.While(state => state.Active, loop => loop
					.Delay(state => state.Wait)
					.Execute(state => state.Log.Add("pass"))
				)
				.Execute(state => state.Log.Add("after"))
			)
			.OnTrigger(TestTrigger.Stop, trigger => trigger
				.Execute(state => state.Active = false)
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => state.Log.Add("poked"))
			);
}
