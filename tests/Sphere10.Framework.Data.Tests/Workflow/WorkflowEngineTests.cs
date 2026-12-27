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

/// <summary>Tests the units of work of a start and of a step of Main, one verb and one step result at a time.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class WorkflowEngineTests {
	private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	/// <summary>A start creates the record at the first step of Main, active and due at once, and runs no step.</summary>
	[Test]
	public async Task Start_CreatesAnActiveInstanceAtTheFirstStep() {
		// Start a workflow of two steps
		var definition = TwoSteps().WithVersion(4).Build();
		var state = new TestState();
		var instance = await definition.StartAndArriveAsync(state, TestTrigger.Poke, Start);

		// The record names its workflow and rests at step 1, due now
		Assert.That(instance.ID, Is.Not.EqualTo(Guid.Empty));
		Assert.That(instance.WorkflowName, Is.EqualTo("TwoSteps"));
		Assert.That(instance.WorkflowVersion, Is.EqualTo(4));
		Assert.That(instance.StepFingerprint, Is.EqualTo(definition.StepFingerprint));
		Assert.That(instance.Layout, Is.EqualTo(definition.Layout));
		Assert.That(instance.Step, Is.EqualTo(1));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Active));
		Assert.That(instance.StartTrigger, Is.EqualTo("TestTrigger.Poke"));
		Assert.That(instance.StartedOn, Is.EqualTo(Start));
		Assert.That(instance.State, Is.SameAs(state));
		Assert.That(instance.DueTime, Is.EqualTo(Start));
		Assert.That(state.Log, Is.Empty);
		Assert.That(instance.History.Select(record => record.Kind), Is.EqualTo(new[] { WorkflowHistoryKind.Started }));
	}

	/// <summary>Each unit of work executes one step, and the instance completes after the last step of Main.</summary>
	[Test]
	public async Task Run_ExecutesOneStepPerUnit_AndCompletesAfterTheLast() {
		// Start a workflow of two steps
		var definition = TwoSteps().Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);

		// The first unit executes the first step only
		await definition.RunAsync(instance, Start.AddMinutes(1));
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "A" }));
		Assert.That(instance.Step, Is.EqualTo(2));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddMinutes(1)));
		Assert.That(instance.UpdatedOn, Is.EqualTo(Start.AddMinutes(1)));

		// The second unit executes the last step, which ends the workflow
		await definition.RunAsync(instance, Start.AddMinutes(2));
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "A", "B" }));
		Assert.That(instance.Step, Is.EqualTo(WorkflowBuilder.EndStep));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
		Assert.That(instance.DueTime, Is.Null);
		Assert.That(() => definition.RunAsync(instance, Start), Throws.InvalidOperationException);
	}

	/// <summary>The four shapes of a step method all run, awaited where they are asynchronous.</summary>
	[Test]
	public async Task Execute_RunsEachOfTheFourStepShapes() {
		// One step of each shape
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Shapes")
			.Main(main => main
				.Execute(Synchronous)
				.Execute(Asynchronous)
				.Execute(SynchronousWithResult)
				.Execute(AsynchronousWithResult)
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		await definition.RunWhileDueAsync(instance, Start);

		// Each ran in turn and is named by its method
		var names = new[] { nameof(Synchronous), nameof(Asynchronous), nameof(SynchronousWithResult), nameof(AsynchronousWithResult) };
		Assert.That(instance.State.Log, Is.EqualTo(names));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
		Assert.That(definition.GetStepListing().Split(Environment.NewLine), Is.EqualTo(names.Select((name, index) => $"{index + 1}  {name}")));
	}

	/// <summary>The children of an If run when its condition holds for the state and are skipped otherwise.</summary>
	[TestCase(true, "inside,after")]
	[TestCase(false, "after")]
	public async Task If_RunsItsChildrenOnlyWhenTheConditionHolds(bool active, string expected) {
		// A workflow that begins with an If, which the instance passes through without resting at it
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("If")
			.Main(main => main
				.If(state => state.Active, block => block
					.Execute(state => state.Log.Add("inside"))
				)
				.Execute(state => state.Log.Add("after"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState { Active = active }, null, Start);
		Assert.That(instance.Step, Is.EqualTo(active ? 2 : 3));

		// Run to the end
		await definition.RunWhileDueAsync(instance, Start);
		Assert.That(string.Join(",", instance.State.Log), Is.EqualTo(expected));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
	}

	/// <summary>The children of a While run for as long as its condition holds, which is tested at the top of every pass.</summary>
	[Test]
	public async Task While_RunsItsChildrenForAsLongAsTheConditionHolds() {
		// A loop that counts to three
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("While")
			.Main(main => main
				.While(state => state.Count < 3, loop => loop
					.Execute(state => state.Log.Add($"pass {state.Count}"))
					.Execute(state => state.Count++)
				)
				.Execute(state => state.Log.Add("after"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		await definition.RunWhileDueAsync(instance, Start);

		// Three passes, then the step after the loop
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "pass 0", "pass 1", "pass 2", "after" }));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
	}

	/// <summary>A While whose condition does not hold at the start is skipped, and a workflow that is only such a loop completes at its start.</summary>
	[Test]
	public async Task While_ThatDoesNotHold_IsSkipped() {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Skipped")
			.Main(main => main
				.While(state => state.Active, loop => loop
					.Execute(state => state.Log.Add("never"))
				)
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
		Assert.That(instance.State.Log, Is.Empty);
	}

	/// <summary>A Delay stores its wake time on arrival, rests until then and moves on when woken in time.</summary>
	[Test]
	public async Task Delay_RestsUntilItsWakeTime() {
		// A step, a delay of an hour and another step
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Delay")
			.Main(main => main
				.Execute(state => state.Log.Add("A"))
				.Delay(state => state.Wait)
				.Execute(state => state.Log.Add("B"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState { Wait = TimeSpan.FromHours(1) }, null, Start);

		// Leaving the first step arrives at the delay, which reads its duration once
		await definition.RunAsync(instance, Start);
		Assert.That(instance.Step, Is.EqualTo(2));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddHours(1)));
		instance.State.Wait = TimeSpan.FromDays(1);

		// A wake before the time rests, and the due time stays
		await definition.RunAsync(instance, Start.AddMinutes(30));
		Assert.That(instance.Step, Is.EqualTo(2));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddHours(1)));

		// The wake at the time moves on to the next step, which is due at once and has not run yet
		await definition.RunAsync(instance, Start.AddHours(1));
		Assert.That(instance.Step, Is.EqualTo(3));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddHours(1)));
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "A" }));
	}

	/// <summary>GoToIf jumps to its label when the condition holds and moves on otherwise. A label is passed through.</summary>
	[TestCase(true, "A,B")]
	[TestCase(false, "A,middle,B")]
	public async Task GoToIf_JumpsToItsLabelOnlyWhenTheConditionHolds(bool active, string expected) {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("GoToIf")
			.Main(main => main
				.Execute(state => state.Log.Add("A"))
				.GoToIf(state => state.Active, "Skip")
				.Execute(state => state.Log.Add("middle"))
				.Label("Skip")
				.Execute(state => state.Log.Add("B"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState { Active = active }, null, Start);
		await definition.RunWhileDueAsync(instance, Start);
		Assert.That(string.Join(",", instance.State.Log), Is.EqualTo(expected));
	}

	/// <summary>GoTo jumps backwards as well as forwards, so a label and a jump make a loop.</summary>
	[Test]
	public async Task GoTo_JumpsBackToALabel() {
		// A loop made of a label, a conditional way out and a jump back
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("GoTo")
			.Main(main => main
				.Label("Top")
				.Execute(state => state.Count++)
				.GoToIf(state => state.Count >= 3, "Out")
				.GoTo("Top")
				.Label("Out")
				.Execute(state => state.Log.Add($"count {state.Count}"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		await definition.RunWhileDueAsync(instance, Start);
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "count 3" }));
	}

	/// <summary>A step result of GoTo jumps to the named label of the step's block.</summary>
	[Test]
	public async Task StepResultGoTo_JumpsToTheNamedLabel() {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("ResultGoTo")
			.Main(main => main
				.Execute(state => state.Active ? StepResult.GoTo("End") : StepResult.Next)
				.Execute(state => state.Log.Add("middle"))
				.Label("End")
				.Execute(state => state.Log.Add("end"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState { Active = true }, null, Start);
		await definition.RunWhileDueAsync(instance, Start);
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "end" }));
	}

	/// <summary>A step result that names a label of another block, or no label at all, fails the step.</summary>
	[TestCase("InCommand")]
	[TestCase("Missing")]
	public async Task StepResultGoTo_ToALabelOutsideTheBlock_Throws(string label) {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("ResultGoToOutside")
			.Main(main => main
				.Execute(state => StepResult.GoTo(label))
				.Call("Command")
			)
			.Command("Command", command => command
				.Label("InCommand")
				.Execute(state => state.Log.Add("command"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		Assert.That(() => definition.RunAsync(instance, Start), Throws.InvalidOperationException.With.Message.Contains($"'{label}'"));
		Assert.That(instance.Step, Is.EqualTo(1));
	}

	/// <summary>A step result of RunAgainAfter or RunAgainAt rests at the step and executes it again when woken.</summary>
	[TestCase(true)]
	[TestCase(false)]
	public async Task StepResultRunAgain_RestsAtTheStepUntilItsTime(bool after) {
		// A step that asks to run again twice before it moves on
		var later = Start.AddMinutes(10);
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("RunAgain")
			.Main(main => main
				.Execute(state => ++state.Count < 3 ? (after ? StepResult.RunAgainAfter(TimeSpan.FromMinutes(10)) : StepResult.RunAgainAt(later)) : StepResult.Next)
				.Execute(state => state.Log.Add("after"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);

		// The first run rests at the step with a later due time
		await definition.RunAsync(instance, Start);
		Assert.That(instance.Step, Is.EqualTo(1));
		Assert.That(instance.DueTime, Is.EqualTo(later));
		Assert.That(instance.State.Count, Is.EqualTo(1));

		// The second run rests again, and the third moves on
		later = later.AddMinutes(10);
		await definition.RunAsync(instance, Start.AddMinutes(10));
		Assert.That(instance.Step, Is.EqualTo(1));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddMinutes(20)));
		await definition.RunAsync(instance, Start.AddMinutes(20));
		Assert.That(instance.Step, Is.EqualTo(2));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddMinutes(20)));
	}

	/// <summary>A step result of Complete in Main ends the workflow at once.</summary>
	[Test]
	public async Task StepResultComplete_InMain_EndsTheWorkflow() {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Complete")
			.Main(main => main
				.Execute(state => StepResult.Complete)
				.Execute(state => state.Log.Add("never"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		await definition.RunAsync(instance, Start);
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
		Assert.That(instance.State.Log, Is.Empty);
	}

	/// <summary>A step method that returns no result object moves on, as one that returns Next does.</summary>
	[Test]
	public async Task StepResult_OfNull_MovesOn() {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Null")
			.Main(main => main
				.Execute(state => (StepResult)null)
				.Execute(state => state.Log.Add("after"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		await definition.RunAsync(instance, Start);
		Assert.That(instance.Step, Is.EqualTo(2));
	}

	/// <summary>A Call runs its command's whole block inside its own unit of work and then moves on. A command can call another.</summary>
	[Test]
	public async Task Call_RunsTheWholeCommandInOneUnit() {
		// A command with a loop that calls a second command
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Call")
			.Main(main => main
				.Execute(state => state.Log.Add("A"))
				.Call("Outer")
				.Execute(state => state.Log.Add("C"))
			)
			.Command("Outer", command => command
				.While(state => state.Count < 2, loop => loop
					.Execute(state => state.Count++)
					.Call("Inner")
				)
				.Execute(state => state.Log.Add("outer ends"))
			)
			.Command("Inner", command => command
				.Execute(state => state.Log.Add($"inner {state.Count}"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);

		// The instance rests at the Call, whose unit runs both commands to their ends
		await definition.RunAsync(instance, Start);
		Assert.That(instance.Step, Is.EqualTo(2));
		await definition.RunAsync(instance, Start);
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "A", "inner 1", "inner 2", "outer ends" }));
		Assert.That(instance.Step, Is.EqualTo(4));

		// The step after the Call follows
		await definition.RunAsync(instance, Start);
		Assert.That(instance.State.Log.Last(), Is.EqualTo("C"));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
	}

	/// <summary>A step result of Complete inside a command ends the command only, and the workflow carries on after its Call.</summary>
	[Test]
	public async Task StepResultComplete_InACommand_EndsTheCommandOnly() {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("CompleteInCommand")
			.Main(main => main
				.Call("Command")
				.Execute(state => state.Log.Add("after"))
			)
			.Command("Command", command => command
				.Execute(state => StepResult.Complete)
				.Execute(state => state.Log.Add("never"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		await definition.RunWhileDueAsync(instance, Start);
		Assert.That(instance.State.Log, Is.EqualTo(new[] { "after" }));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
	}

	/// <summary>A command is one unit of work and cannot wait, so a step of it that asks to run again fails its Call.</summary>
	[Test]
	public async Task StepResultRunAgain_InACommand_Throws() {
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("RunAgainInCommand")
			.Main(main => main
				.Call("Command")
			)
			.Command("Command", command => command
				.Execute(state => StepResult.RunAgainAfter(TimeSpan.FromMinutes(1)))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		Assert.That(() => definition.RunAsync(instance, Start), Throws.InvalidOperationException.With.Message.Contains("only a step of Main"));
	}

	/// <summary>Entry hooks run on arrival and not again when the step executes again. Exit hooks run when the step is left.</summary>
	[Test]
	public async Task EntryAndExitHooks_RunOnArrivalAndOnLeaving() {
		// Two steps with hooks, the first of which executes twice
		var hooks = new List<string>();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Hooks")
			.Main(main => main
				.Execute(
					state => ++state.Count < 2 ? StepResult.RunAgainAfter(TimeSpan.Zero) : StepResult.Next,
					configuration => configuration
						.OnEntry(() => hooks.Add("enter 1"))
						.OnExit(() => hooks.Add("exit 1"))
				)
				.Execute(
					state => state.Log.Add("B"),
					(configuration, instance) => configuration
						.OnEntry(() => hooks.Add($"enter 2 at count {instance.State.Count}"))
				)
			)
			.Build();

		// The start arrives at the first step, whose entry hook runs before its method
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		Assert.That(hooks, Is.EqualTo(new[] { "enter 1" }));

		// Executing again runs no hook, and leaving runs the exit hook and the next step's entry hook, which reads the instance's state
		await definition.RunAsync(instance, Start);
		Assert.That(hooks, Is.EqualTo(new[] { "enter 1" }));
		await definition.RunAsync(instance, Start);
		Assert.That(hooks, Is.EqualTo(new[] { "enter 1", "exit 1", "enter 2 at count 2" }));
	}

	/// <summary>The hooks of an If or a While run once when its children are entered from outside and once when they are left.</summary>
	[Test]
	public async Task ParentHooks_RunOnceAroundTheirChildren() {
		// A loop of two passes with hooks on the While
		var hooks = new List<string>();
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("ParentHooks")
			.Main(main => main
				.While(
					state => state.Count < 2,
					loop => loop
						.Execute(state => state.Count++),
					configuration => configuration
						.OnEntry(() => hooks.Add("enter loop"))
						.OnExit(() => hooks.Add("exit loop"))
				)
				.Execute(state => state.Log.Add("after"))
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		await definition.RunWhileDueAsync(instance, Start);

		// Two passes entered and left the loop once
		Assert.That(instance.State.Count, Is.EqualTo(2));
		Assert.That(hooks, Is.EqualTo(new[] { "enter loop", "exit loop" }));
	}

	/// <summary>A step that throws lets its exception out of the unit of work, and the instance stays at the step.</summary>
	[Test]
	public async Task Run_WhenTheStepThrows_LetsTheExceptionOut() {
		var definition = Failing(null).Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		Assert.That(() => definition.RunAsync(instance, Start), Throws.TypeOf<FormatException>().With.Message.EqualTo("broken"));
		Assert.That(instance.Step, Is.EqualTo(1));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Active));
	}

	/// <summary>A workflow without an error handler suspends an instance whose step threw, which takes it off the schedule.</summary>
	[Test]
	public async Task ApplyError_WithoutAHandler_SuspendsTheInstance() {
		// Report a failure of the step the instance is at
		var definition = Failing(null).Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		definition.ApplyError(instance, new FormatException("broken"), Start.AddMinutes(1));

		// The instance is suspended and never due, and the error is in its history
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Suspended));
		Assert.That(instance.DueTime, Is.Null);
		Assert.That(instance.Attempt, Is.EqualTo(1));
		Assert.That(instance.History.Last().Kind, Is.EqualTo(WorkflowHistoryKind.Error));
		Assert.That(instance.History.Last().Step, Is.EqualTo(1));
		Assert.That(instance.History.Last().Detail, Is.EqualTo("FormatException: broken (Suspend)"));
		Assert.That(() => definition.RunAsync(instance, Start), Throws.InvalidOperationException);
	}

	/// <summary>An error handler that asks for a retry keeps the instance on the schedule, due after the interval, and counts the attempts.</summary>
	[Test]
	public async Task ApplyError_WithARetry_SchedulesTheStepAgain() {
		// A handler that retries after five minutes and sees the exception
		Exception seen = null;
		var definition = Failing(exception => {
			seen = exception;
			return WorkflowErrorAction.RetryAfter(TimeSpan.FromMinutes(5));
		}).Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		var error = new FormatException("broken");

		// Two failures in a row count two attempts
		definition.ApplyError(instance, error, Start);
		definition.ApplyError(instance, error, Start.AddMinutes(5));
		Assert.That(seen, Is.SameAs(error));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Active));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddMinutes(10)));
		Assert.That(instance.Attempt, Is.EqualTo(2));

		// The retry that succeeds leaves the step, which clears the count
		instance.State.Active = true;
		await definition.RunAsync(instance, Start.AddMinutes(10));
		Assert.That(instance.Step, Is.EqualTo(2));
		Assert.That(instance.Attempt, Is.EqualTo(0));
	}

	/// <summary>An error handler that asks for termination ends the instance.</summary>
	[Test]
	public async Task ApplyError_WithTermination_TerminatesTheInstance() {
		var definition = Failing(_ => WorkflowErrorAction.Terminate).Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		definition.ApplyError(instance, new FormatException("broken"), Start);
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Terminated));
		Assert.That(instance.DueTime, Is.Null);
	}

	/// <summary>A suspended instance that is resumed is active again, due at once at the step it failed at.</summary>
	[Test]
	public async Task Resume_PutsASuspendedInstanceBackOnTheSchedule() {
		// Suspend an instance at its first step
		var definition = Failing(null).Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		Assert.That(() => definition.Resume(instance, Start), Throws.InvalidOperationException);
		definition.ApplyError(instance, new FormatException("broken"), Start);

		// Resume it later
		definition.Resume(instance, Start.AddHours(1));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Active));
		Assert.That(instance.Step, Is.EqualTo(1));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddHours(1)));
		Assert.That(instance.History.Last().Kind, Is.EqualTo(WorkflowHistoryKind.Resumed));
	}

	/// <summary>An instance keeps one history record per unit of work, up to the workflow's limit, oldest dropped first.</summary>
	[TestCase(50, "Started,Step,Step,Step,Step")]
	[TestCase(2, "Step,Step")]
	[TestCase(0, "")]
	public async Task History_KeepsTheLatestRecordsUpToTheLimit(int limit, string expected) {
		// A workflow whose one step executes four times
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("History")
			.WithHistoryLimit(limit)
			.Main(main => main
				.Execute(Repeat)
			)
			.Build();
		var instance = await definition.StartAndArriveAsync(new TestState(), null, Start);
		for (var minute = 1; minute <= 4; minute++)
			await definition.RunAsync(instance, Start.AddMinutes(minute));

		// The records name the step and carry the time of their unit
		Assert.That(string.Join(",", instance.History.Select(record => record.Kind)), Is.EqualTo(expected));
		if (limit > 0) {
			Assert.That(instance.History.Last().Name, Is.EqualTo(nameof(Repeat)));
			Assert.That(instance.History.Last().Step, Is.EqualTo(1));
			Assert.That(instance.History.Last().Time, Is.EqualTo(Start.AddMinutes(4)));
		}
	}

	// A workflow of two steps that log A and B.
	private static WorkflowBuilder<TestState> TwoSteps()
		=> WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("TwoSteps")
			.Main(main => main
				.Execute(state => state.Log.Add("A"))
				.Execute(state => state.Log.Add("B"))
			);

	// A workflow whose first step throws until the state is active, with the given error handler when there is one.
	private static WorkflowBuilder<TestState> Failing(Func<Exception, WorkflowErrorAction> handler) {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Failing")
			.Main(main => main
				.Execute(state => {
					if (!state.Active)
						throw new FormatException("broken");
				})
				.Execute(state => state.Log.Add("after"))
			);
		return handler != null ? builder.OnError(handler) : builder;
	}

	// A step that asks to run again a minute later, every time.
	private static StepResult Repeat(TestState state) => StepResult.RunAgainAfter(TimeSpan.FromMinutes(1));

	// A step that returns nothing.
	private static void Synchronous(TestState state) => state.Log.Add(nameof(Synchronous));

	// A step that returns a task.
	private static async Task Asynchronous(TestState state) {
		await Task.Yield();
		state.Log.Add(nameof(Asynchronous));
	}

	// A step that returns its result.
	private static StepResult SynchronousWithResult(TestState state) {
		state.Log.Add(nameof(SynchronousWithResult));
		return StepResult.Next;
	}

	// A step that returns a task of its result.
	private static async Task<StepResult> AsynchronousWithResult(TestState state) {
		await Task.Yield();
		state.Log.Add(nameof(AsynchronousWithResult));
		return StepResult.Next;
	}
}
