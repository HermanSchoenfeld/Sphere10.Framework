// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>Tests what the workflow builder records and what <c>Build</c> rejects.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class WorkflowBuilderTests {

	/// <summary>The real subscription workflow lists its steps with the numbers the counter assigns in written order.</summary>
	[Test]
	public void StepListing_OfTheSubscriptionWorkflow_NumbersStepsInWrittenOrder() {
		// Today's subscription workflow, with the same structure
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Purchase Product License Subscription")
			.Main(builder => builder
				.Execute(InitiateSubscription)
				.Execute(ShipSoftwareLicense)
				.Execute(NotifyOrderLineCompleted)
				.While(state => state.Active, period => period
					.Delay(state => state.Wait)
					.Execute(LoadSubscription)
					.If(state => state.Active, reminder => reminder
						.Execute(PaymentReminder)
						.Delay(state => state.Wait)
						.Execute(LoadSubscription)
						.If(state => state.Active, renewal => renewal
							.Execute(RenewSubscription)
							.Execute(LoadSubscription)
							.If(state => state.Active, renewed => renewed
								.Execute(RenewSoftwareLicense)
							)
						)
					)
				)
				.Execute(CancelSoftwareLicense)
			)
			.Build();

		// A step is named by its method and indented once per parent around it
		var expected = string.Join(
			Environment.NewLine,
			" 1  InitiateSubscription",
			" 2  ShipSoftwareLicense",
			" 3  NotifyOrderLineCompleted",
			" 4  While",
			" 5    Delay",
			" 6    LoadSubscription",
			" 7    If",
			" 8      PaymentReminder",
			" 9      Delay",
			"10      LoadSubscription",
			"11      If",
			"12        RenewSubscription",
			"13        LoadSubscription",
			"14        If",
			"15          RenewSoftwareLicense",
			"16  CancelSoftwareLicense"
		);
		Assert.That(definition.GetStepListing(), Is.EqualTo(expected));
	}

	/// <summary>A workflow with commands and triggers lists each block under a heading, and a command begins with the label of its name.</summary>
	[Test]
	public void StepListing_OfAWorkflowWithCommandsAndTriggers_HeadsEachBlock() {
		// A Call mentions the command before the command is declared, which reserves the number of its label
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Demo")
			.Main(builder => builder
				.Execute(InitiateSubscription)
				.Call("Cancel")
				.Execute(CancelSoftwareLicense)
			)
			.Command("Cancel", command => command
				.Execute(state => state.Active = false)
			)
			.OnTrigger(TestTrigger.Stop, trigger => trigger
				.Call("Cancel")
			)
			.Build();

		// The label took the number its first mention reserved, and a lambda is named by its verb
		var expected = string.Join(
			Environment.NewLine,
			"Main",
			"1  InitiateSubscription",
			"2  Call Cancel",
			"4  CancelSoftwareLicense",
			"Command Cancel",
			"3  Cancel",
			"5  Execute",
			"OnTrigger Stop",
			"6  Call Cancel"
		);
		Assert.That(definition.GetStepListing(), Is.EqualTo(expected));
		Assert.That(definition.Triggers, Is.EqualTo(new Enum[] { TestTrigger.Stop }));
	}

	/// <summary>The definition carries the name, the version and the history limit the builder was given, with defaults for the last two.</summary>
	[Test]
	public void Build_CarriesNameVersionAndHistoryLimit() {
		// One workflow with the defaults and one with its own values
		var plain = Simple().Build();
		var versioned = Simple().WithVersion(3).WithHistoryLimit(7).Build();

		// The defaults are version 1 and 50 history records
		Assert.That(plain.Name, Is.EqualTo("Simple"));
		Assert.That(plain.Version, Is.EqualTo(1));
		Assert.That(plain.HistoryLimit, Is.EqualTo(50));
		Assert.That(versioned.Version, Is.EqualTo(3));
		Assert.That(versioned.HistoryLimit, Is.EqualTo(7));
	}

	/// <summary>The step fingerprint is the same for the same steps and changes when a step is added.</summary>
	[Test]
	public void StepFingerprint_ChangesWithTheSteps() {
		// The same workflow twice, and once with a further step
		var first = Simple().Build();
		var second = Simple().Build();
		var changed = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Simple")
			.Main(builder => builder
				.Execute(InitiateSubscription)
				.Execute(ShipSoftwareLicense)
			)
			.Build();

		// Only the changed workflow differs
		Assert.That(second.StepFingerprint, Is.EqualTo(first.StepFingerprint));
		Assert.That(changed.StepFingerprint, Is.Not.EqualTo(first.StepFingerprint));
	}

	/// <summary>LabelOf gives the number of a label before the line that places it, and the placed label takes that number.</summary>
	[Test]
	public void LabelOf_ReservesTheNumberOfALabelAtItsFirstMention() {
		// The label is mentioned by LabelOf before it is placed
		var reserved = 0;
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Labels")
			.Main(builder => {
				reserved = builder.LabelOf("Later");
				builder
					.Execute(InitiateSubscription)
					.Label("Later")
					.Execute(ShipSoftwareLicense);
			})
			.Build();

		// The label's step has the reserved number, which is lower than the step written before it
		Assert.That(reserved, Is.EqualTo(1));
		Assert.That(definition.GetStepListing().Split(Environment.NewLine), Is.EqualTo(new[] { "2  InitiateSubscription", "1  Later", "3  ShipSoftwareLicense" }));
	}

	/// <summary>The diagram shows steps as nodes, conditions as diamonds with both ways out, calls into commands and triggers.</summary>
	[Test]
	public void ToMermaid_ShowsStepsConditionsCallsAndTriggers() {
		// A workflow with a loop, a command and a trigger
		var definition = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Diagram")
			.Main(builder => builder
				.While(state => state.Active, loop => loop
					.Call("Cancel")
				)
				.Execute(CancelSoftwareLicense)
			)
			.Command("Cancel", command => command
				.Execute(InitiateSubscription)
			)
			.OnTrigger(TestTrigger.Stop, trigger => trigger
				.Execute(ShipSoftwareLicense)
			)
			.Build();

		// The lines of the flowchart
		var lines = definition.ToMermaid().Split(Environment.NewLine).Select(line => line.Trim()).ToArray();
		Assert.That(lines[0], Is.EqualTo("flowchart TD"));
		Assert.That(lines, Does.Contain("s1{\"1 While\"}"));
		Assert.That(lines, Does.Contain("s4[\"4 CancelSoftwareLicense\"]"));
		Assert.That(lines, Does.Contain("start([Start]) --> s1"));
		Assert.That(lines, Does.Contain("s1 -- \"yes\" --> s2"));
		Assert.That(lines, Does.Contain("s1 -- \"no\" --> s4"));
		Assert.That(lines, Does.Contain("s2 --> s1"));
		Assert.That(lines, Does.Contain("s2 -.-> s3"));
		Assert.That(lines, Does.Contain("s4 --> e0"));
		Assert.That(lines, Does.Contain("t2[/\"TestTrigger.Stop\"/] -.-> s6"));
	}

	/// <summary>A workflow needs a name.</summary>
	[Test]
	public void Build_WithoutAName_IsRejected() {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.Main(main => main
				.Execute(InitiateSubscription)
			);
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("needs a name"));
	}

	/// <summary>A workflow needs a Main block.</summary>
	[Test]
	public void Build_WithoutMain_IsRejected() {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("NoMain");
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("has no Main block"));
	}

	/// <summary>A Main block, a command, a trigger block, an If and a While each need at least one step.</summary>
	[TestCase("Main")]
	[TestCase("Command")]
	[TestCase("OnTrigger")]
	[TestCase("If")]
	[TestCase("While")]
	public void Build_WithAnEmptyBlock_IsRejected(string empty) {
		// A workflow whose named block has no steps
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Empty")
			.Main(main => {
				if (empty == "Main")
					return;
				main.Execute(InitiateSubscription);
				if (empty == "If")
					main.If(state => state.Active, block => { });
				if (empty == "While")
					main.While(state => state.Active, block => { });
				if (empty == "Command")
					main.Call("Nothing");
			});
		if (empty == "Command")
			builder.Command("Nothing", command => { });
		if (empty == "OnTrigger")
			builder.OnTrigger(TestTrigger.Poke, trigger => { });

		// The message names the empty block
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("is empty"));
	}

	/// <summary>A workflow has exactly one Main block.</summary>
	[Test]
	public void Main_ASecondTime_IsRejected() {
		var builder = Simple();
		Assert.That(() => builder.Main(main => main.Execute(ShipSoftwareLicense)), Throws.InvalidOperationException.With.Message.Contains("exactly one Main"));
	}

	/// <summary>A command and a trigger block are one transaction each, so neither can contain a Delay.</summary>
	[TestCase(true)]
	[TestCase(false)]
	public void Build_WithADelayOutsideMain_IsRejected(bool inCommand) {
		// A Delay in a command or in a trigger block
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Waits")
			.Main(main => main
				.Call("Sleep")
			)
			.Command("Sleep", command => {
				command.Execute(InitiateSubscription);
				if (inCommand)
					command.Delay(state => state.Wait);
			})
			.OnTrigger(TestTrigger.Poke, trigger => {
				trigger.Execute(ShipSoftwareLicense);
				if (!inCommand)
					trigger.Delay(state => state.Wait);
			});

		// Only Main can wait
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("only Main can wait"));
	}

	/// <summary>A string label is placed exactly once.</summary>
	[Test]
	public void Build_WithALabelPlacedTwice_IsRejected() {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Twice")
			.Main(main => main
				.Label("Here")
				.Execute(InitiateSubscription)
				.Label("Here")
			);
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("'Here'").And.Message.Contains("placed twice"));
	}

	/// <summary>A string label that is mentioned has to be placed, whether a jump or LabelOf mentioned it.</summary>
	[TestCase(true)]
	[TestCase(false)]
	public void Build_WithALabelThatIsNeverPlaced_IsRejected(bool mentionedByJump) {
		// A label that only a jump or only LabelOf mentions
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Nowhere")
			.Main(main => {
				main.Execute(InitiateSubscription);
				if (mentionedByJump)
					main.GoToIf(state => state.Active, "Nowhere");
				else
					main.LabelOf("Nowhere");
			});

		// The message names the label
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("'Nowhere'").And.Message.Contains("never placed"));
	}

	/// <summary>A callback that mentions a label for the first time finds the numbering closed, because the label can no longer be placed.</summary>
	[Test]
	public void Build_WithACallbackThatMentionsAnUnknownLabel_IsRejected() {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Late")
			.Main(main => main
				.Execute(InitiateSubscription, configuration => configuration.Permit(TestTrigger.Poke, main.LabelOf("Late")))
			);
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("'Late'").And.Message.Contains("never placed"));
	}

	/// <summary>A Call runs a command and nothing else.</summary>
	[Test]
	public void Build_WithACallToALabelThatIsNotACommand_IsRejected() {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("NotACommand")
			.Main(main => main
				.Label("Plain")
				.Execute(InitiateSubscription)
				.Call("Plain")
			);
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("is not a command"));
	}

	/// <summary>A command cannot reach itself, directly or through other commands.</summary>
	[TestCase(true)]
	[TestCase(false)]
	public void Build_WithACommandThatReachesItself_IsRejected(bool directly) {
		// A command that calls itself, or two commands that call each other
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Recursive")
			.Main(main => main
				.Call("First")
			)
			.Command("First", command => command
				.Execute(InitiateSubscription)
				.Call(directly ? "First" : "Second")
			)
			.Command("Second", command => command
				.Execute(ShipSoftwareLicense)
				.Call("First")
			);

		// The message says so
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("reaches itself"));
	}

	/// <summary>A jump stays inside the block that contains it.</summary>
	[Test]
	public void Build_WithAJumpThatLeavesItsBlock_IsRejected() {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Escapes")
			.Main(main => main
				.Execute(InitiateSubscription)
				.Label("InMain")
				.Call("Escape")
			)
			.Command("Escape", command => command
				.GoToIf(state => state.Active, "InMain")
				.Execute(ShipSoftwareLicense)
			);
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("outside Command Escape"));
	}

	/// <summary>A trigger has one OnTrigger block.</summary>
	[Test]
	public void Build_WithTwoBlocksForOneTrigger_IsRejected() {
		var builder = Simple()
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(ShipSoftwareLicense)
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(CancelSoftwareLicense)
			);
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("more than one OnTrigger block for TestTrigger.Poke"));
	}

	/// <summary>The builder's own triggers cannot be a workflow's triggers.</summary>
	[Test]
	public void OnTrigger_WithOneOfTheBuildersTriggers_IsRejected()
		=> Assert.That(() => Simple().OnTrigger(WorkflowTrigger.Next, trigger => trigger.Execute(ShipSoftwareLicense)), Throws.ArgumentException);

	/// <summary>A Stateless callback cannot add behaviour for Run, Next or GoTo, whichever Stateless call it uses.</summary>
	[TestCase("Permit")]
	[TestCase("Ignore")]
	[TestCase("InternalTransition")]
	[TestCase("PermitReentry")]
	[TestCase("PermitDynamic")]
	public void Build_WithACallbackThatUsesOneOfTheBuildersTriggers_IsRejected(string call) {
		// A step whose callback configures one of the builder's triggers
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Tampered")
			.Main(main => main
				.Execute(InitiateSubscription, configuration => {
					if (call == "Permit")
						configuration.Permit(WorkflowTrigger.GoTo, main.LabelOf("End"));
					if (call == "Ignore")
						configuration.Ignore(WorkflowTrigger.GoTo);
					if (call == "InternalTransition")
						configuration.InternalTransition(WorkflowTrigger.GoTo, _ => { });
					if (call == "PermitReentry")
						configuration.PermitReentry(WorkflowTrigger.GoTo);
					if (call == "PermitDynamic")
						configuration.PermitDynamic(WorkflowTrigger.GoTo, () => main.LabelOf("End"));
				})
				.Label("End")
				.Execute(ShipSoftwareLicense)
			);

		// The message names the step
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("step 1").And.Message.Contains("belong to the builder"));
	}

	/// <summary>A callback may configure a workflow's own triggers, and a transition it adds counts as a way to reach a step.</summary>
	[Test]
	public void Build_WithACallbackThatUsesTheWorkflowsOwnTriggers_IsAccepted() {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Own")
			.Main(main => main
				.Execute(InitiateSubscription, configuration => configuration
					.Permit(TestTrigger.Stop, main.LabelOf("End"))
					.Ignore(TestTrigger.Poke)
				)
				.Label("End")
				.Execute(ShipSoftwareLicense)
			);
		Assert.That(() => builder.Build(), Throws.Nothing);
	}

	/// <summary>A callback can only lead to a step the workflow has.</summary>
	[Test]
	public void Build_WithACallbackThatLeadsToAStepThatDoesNotExist_IsRejected() {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Lost")
			.Main(main => main
				.Execute(InitiateSubscription, configuration => configuration.Permit(TestTrigger.Stop, 99))
			);
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("step 99"));
	}

	/// <summary>A step that nothing leads to is rejected.</summary>
	[Test]
	public void Build_WithAStepThatCannotBeReached_IsRejected() {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Dead")
			.Main(main => main
				.Execute(InitiateSubscription)
				.GoTo("End")
				.Execute(ShipSoftwareLicense)
				.Label("End")
				.Execute(CancelSoftwareLicense)
			);
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("ShipSoftwareLicense").And.Message.Contains("cannot be reached"));
	}

	/// <summary>A command that nothing calls cannot be reached either.</summary>
	[Test]
	public void Build_WithACommandThatNothingCalls_IsRejected() {
		var builder = Simple()
			.Command("Unused", command => command
				.Execute(ShipSoftwareLicense)
			);
		Assert.That(() => builder.Build(), Throws.InvalidOperationException.With.Message.Contains("cannot be reached"));
	}

	// A workflow of one step, for tests that add what they are about.
	private static WorkflowBuilder<TestState> Simple()
		=> WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Simple")
			.Main(builder => builder
				.Execute(InitiateSubscription)
			);

	// The step methods of the subscription workflow, in the four shapes a step can have.
	private static void InitiateSubscription(TestState state) => state.Log.Add(nameof(InitiateSubscription));

	private static Task ShipSoftwareLicense(TestState state) {
		state.Log.Add(nameof(ShipSoftwareLicense));
		return Task.CompletedTask;
	}

	private static StepResult NotifyOrderLineCompleted(TestState state) {
		state.Log.Add(nameof(NotifyOrderLineCompleted));
		return StepResult.Next;
	}

	private static async Task<StepResult> LoadSubscription(TestState state) {
		await Task.Yield();
		state.Log.Add(nameof(LoadSubscription));
		return StepResult.Next;
	}

	private static void PaymentReminder(TestState state) => state.Log.Add(nameof(PaymentReminder));

	private static void RenewSubscription(TestState state) => state.Log.Add(nameof(RenewSubscription));

	private static void RenewSoftwareLicense(TestState state) => state.Log.Add(nameof(RenewSoftwareLicense));

	private static void CancelSoftwareLicense(TestState state) => state.Log.Add(nameof(CancelSoftwareLicense));
}
