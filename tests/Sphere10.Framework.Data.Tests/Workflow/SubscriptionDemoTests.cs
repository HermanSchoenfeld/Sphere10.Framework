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

/// <summary>
/// Runs the subscription workflow of the library's design demo from start to end on the engine, once left alone and once cancelled by
/// its two triggers.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class SubscriptionDemoTests {
	private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	/// <summary>The demo's steps are numbered in written order, and the command's label takes the number its first Call reserved.</summary>
	[Test]
	public void StepListing_NumbersTheDemo() {
		var expected = string.Join(
			Environment.NewLine,
			"Main",
			" 1  SendBeginSubscriptionEmail",
			" 2  While",
			" 3    Delay",
			" 4    SendReminderEmail",
			" 5    Delay",
			" 6    Call Cancel",
			" 8  SendEndedSubscriptionEmail",
			"Command Cancel",
			" 7  Cancel",
			" 9  CancelWorkflow",
			"OnTrigger Cancelled",
			"10  SendConfirmCancelEmail",
			"OnTrigger ConfirmCancel",
			"11  Call Cancel"
		);
		Assert.That(BuildDemo(new List<string>()).GetStepListing(), Is.EqualTo(expected));
	}

	/// <summary>Left alone, a subscription sends its reminder when it is due and ends when the reminder offset has passed.</summary>
	[Test]
	public async Task LeftAlone_TheSubscriptionRemindsAndEnds() {
		// A subscription of thirty days with a reminder seven days before its end
		var definition = BuildDemo(new List<string>());
		var instance = await definition.StartAndArriveAsync(NewSubscription(), SubscriptionTrigger.New, Start);

		// The first email goes out at once, and the instance then sleeps until the reminder is due
		await definition.RunWhileDueAsync(instance, Start);
		Assert.That(instance.State.Emails, Is.EqualTo(new[] { "Begin" }));
		Assert.That(instance.Step, Is.EqualTo(3));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddDays(23)));

		// The reminder goes out on day 23, and the instance sleeps for the reminder offset
		await definition.RunWhileDueAsync(instance, Start.AddDays(23));
		Assert.That(instance.State.Emails, Is.EqualTo(new[] { "Begin", "Reminder" }));
		Assert.That(instance.Step, Is.EqualTo(5));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddDays(30)));

		// On day 30 the Cancel command ends the loop's condition, and the last email goes out
		await definition.RunWhileDueAsync(instance, Start.AddDays(30));
		Assert.That(instance.State.Active, Is.False);
		Assert.That(instance.State.Emails, Is.EqualTo(new[] { "Begin", "Reminder", "Ended" }));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
	}

	/// <summary>
	/// Cancelled asks for confirmation and ends nothing. ConfirmCancel runs the Cancel command, which ends the loop the instance sleeps
	/// in, so the subscription ends without waiting for its delay.
	/// </summary>
	[Test]
	public async Task Cancelled_TheSubscriptionEndsWithoutWaitingForItsDelay() {
		// A subscription that sleeps until its reminder is due
		var cancellations = new List<string>();
		var definition = BuildDemo(cancellations);
		var instance = await definition.StartAndArriveAsync(NewSubscription(), SubscriptionTrigger.New, Start);
		await definition.RunWhileDueAsync(instance, Start);

		// Cancelled sends its email and leaves the instance asleep
		Assert.That(await definition.FireTriggerAsync(instance, SubscriptionTrigger.Cancelled, Start.AddDays(1)), Is.True);
		Assert.That(instance.State.Emails, Is.EqualTo(new[] { "Begin", "ConfirmCancel" }));
		Assert.That(instance.State.Active, Is.True);
		Assert.That(instance.Step, Is.EqualTo(3));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddDays(23)));

		// ConfirmCancel runs the command and the exit hook of its Call, and the instance is due at the step after the loop
		Assert.That(await definition.FireTriggerAsync(instance, SubscriptionTrigger.ConfirmCancel, Start.AddDays(2)), Is.True);
		Assert.That(instance.State.Active, Is.False);
		Assert.That(cancellations, Is.EqualTo(new[] { "cancelled" }));
		Assert.That(instance.Step, Is.EqualTo(8));
		Assert.That(instance.DueTime, Is.EqualTo(Start.AddDays(2)));

		// The last email goes out without a reminder
		await definition.RunWhileDueAsync(instance, Start.AddDays(2));
		Assert.That(instance.State.Emails, Is.EqualTo(new[] { "Begin", "ConfirmCancel", "Ended" }));
		Assert.That(instance.Status, Is.EqualTo(WorkflowStatus.Completed));
	}

	/// <summary>
	/// On an orchestrator the demo sleeps through its real delays, takes both triggers while it sleeps and is deleted at its end.
	/// </summary>
	[Test]
	public async Task OnAnOrchestrator_TheSubscriptionRunsAndIsCancelled() {
		// A subscription whose periods are fractions of a second, left alone
		var folder = OrchestratorRun.NewFolder(out var cleanup);
		using var scope = cleanup;
		var cancellations = new List<string>();
		await using var run = new OrchestratorRun(folder, BuildDemo(cancellations));
		var quick = NewSubscription();
		quick.SubscriptionDuration = TimeSpan.FromMilliseconds(900);
		quick.ReminderPeriod = TimeSpan.FromMilliseconds(300);
		quick.ReminderOffset = TimeSpan.FromMilliseconds(300);

		// Its arrival at the second Delay is held until its state is read, so a slow machine cannot let it wake first
		Guid quickID;
		using (var reminded = run.HoldWhen((_, status, step) => status == WorkflowStatus.Active && step == 5)) {
			run.Orchestrator.StartWorkflow(SubscriptionTrigger.New, quick, out quickID);
			Assert.That(await reminded.Reached, Is.EqualTo(quickID));
			Assert.That(await run.Orchestrator.ReadStateAsync<WorkflowData, string[]>(quickID, state => state.Emails.ToArray()), Is.EqualTo(new[] { "Begin", "Reminder" }));
		}
		await run.WhenAsync(quickID, WorkflowStatus.Completed);
		Assert.That(cancellations, Is.Empty);

		// A subscription of thirty days is cancelled by its two triggers and ends without waiting for its delay
		var handle = run.Orchestrator.StartWorkflow(SubscriptionTrigger.New, NewSubscription(), out var id);
		await run.WhenAtStepAsync(id, 3);
		Assert.That(await run.Orchestrator.FireTriggerAsync(id, SubscriptionTrigger.Cancelled), Is.True);
		Assert.That(await run.Orchestrator.ReadStateAsync<WorkflowData, string[]>(id, state => state.Emails.ToArray()), Is.EqualTo(new[] { "Begin", "ConfirmCancel" }));
		Assert.That(await handle.FireTriggerAsync(SubscriptionTrigger.ConfirmCancel), Is.True);
		await run.WhenAsync(id, WorkflowStatus.Completed);
		Assert.That(cancellations, Is.EqualTo(new[] { "cancelled" }));
		Assert.That(await run.Orchestrator.GetWorkflowsAsync(WorkflowStatus.Active), Is.Empty);
	}

	// The demo's workflow as it was written, with a log in place of its LogCancellation method.
	private static WorkflowDefinition<WorkflowData> BuildDemo(List<string> cancellations)
		=> WorkflowBuilder
			.CreateBuilder<WorkflowData>()
			.WithName("NewSubscription")
			.Main(builder => builder
				.Execute(SendBeginSubscriptionEmail)
				.While(state => state.Active, whileBuilder => whileBuilder
					.Delay(state => state.SubscriptionDuration - state.ReminderPeriod)
					.Execute(SendReminderEmail)
					.Delay(state => state.ReminderOffset)
					.Call("Cancel")
				)
				.Execute(SendEndedSubscriptionEmail)
			)
			.Command("Cancel", commandBuilder => commandBuilder
				.Execute(CancelWorkflow)
			)
			.OnTrigger(SubscriptionTrigger.Cancelled, triggerBuilder => triggerBuilder
				.Execute(SendConfirmCancelEmail)
			)
			.OnTrigger(SubscriptionTrigger.ConfirmCancel, triggerBuilder => triggerBuilder
				.Call("Cancel", statelessBuilder => statelessBuilder
					.OnExit(() => cancellations.Add("cancelled"))
				)
			)
			.OnError(exception => WorkflowErrorAction.Suspend)
			.Build();

	// The state of a subscription of thirty days whose reminder goes out seven days before its end.
	private static WorkflowData NewSubscription()
		=> new() {
			UserID = 1,
			ProductID = 2,
			Active = true,
			SubscriptionDuration = TimeSpan.FromDays(30),
			ReminderPeriod = TimeSpan.FromDays(7),
			ReminderOffset = TimeSpan.FromDays(7)
		};

	// The demo's step methods, which record the email they stand for.
	private static void SendBeginSubscriptionEmail(WorkflowData state) => state.Emails.Add("Begin");

	private static void SendReminderEmail(WorkflowData state) => state.Emails.Add("Reminder");

	private static void SendEndedSubscriptionEmail(WorkflowData state) => state.Emails.Add("Ended");

	private static void SendConfirmCancelEmail(WorkflowData state) => state.Emails.Add("ConfirmCancel");

	private static void CancelWorkflow(WorkflowData state) => state.Active = false;

	#region Inner Types

	/// <summary>The demo's state, with the emails its steps sent in place of a mail service.</summary>
	private class WorkflowData {

		/// <summary>The subscriber.</summary>
		public int UserID { get; set; }

		/// <summary>The product subscribed to.</summary>
		public int ProductID { get; set; }

		/// <summary>Whether the subscription runs. The workflow's loop holds while it does.</summary>
		public bool Active { get; set; }

		/// <summary>How long one period of the subscription lasts.</summary>
		public TimeSpan SubscriptionDuration { get; set; }

		/// <summary>How long before the end of a period the reminder goes out.</summary>
		public TimeSpan ReminderPeriod { get; set; }

		/// <summary>How long after the reminder the subscription is cancelled.</summary>
		public TimeSpan ReminderOffset { get; set; }

		/// <summary>The emails the steps sent, in order.</summary>
		public List<string> Emails { get; set; } = new();
	}

	/// <summary>The demo's triggers.</summary>
	private enum SubscriptionTrigger {

		/// <summary>Starts a subscription.</summary>
		New,

		/// <summary>The subscriber asked to cancel.</summary>
		Cancelled,

		/// <summary>The subscriber confirmed the cancellation.</summary>
		ConfirmCancel
	}

	#endregion
}
