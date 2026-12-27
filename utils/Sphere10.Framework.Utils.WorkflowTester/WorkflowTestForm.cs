// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data;
using Sphere10.Framework.Data.Workflow;
using Sphere10.Framework.Windows.Forms;

namespace Sphere10.Framework.Utils.WorkflowTester;

/// <summary>
/// Main window of the tester. It runs a <see cref="WorkflowOrchestrator"/> with a subscription workflow and two step workflows, starts and
/// resumes instances of them, lets the user choose a step that fails and writes what the workflows do to a text box and to the console.
/// </summary>
/// <remarks>
/// The orchestrator keeps the session's workflows in a temporary folder, which is deleted when the form closes. A step writes to
/// the text box through the form's thread, so the form never blocks that thread. Its handlers await their calls, and closing awaits the
/// orchestrator.
/// </remarks>
public partial class WorkflowTestForm : Form {
	private readonly TextWriter _output;
	private readonly List<Guid> _knownWorkflowInstances;
	private readonly string _storeFolder;
	private readonly WorkflowOrchestrator _orchestrator;
	private readonly Task _running;
	private volatile bool _cancelSubscription;
	private volatile int _errorStep;
	private volatile bool _delay;
	private int _testWorkflowsStarted;
	private bool _stopping;
	private bool _stopped;

	/// <summary>Builds the three workflows and runs an orchestrator with them over a store file of this session.</summary>
	public WorkflowTestForm() {
		// What the workflows do goes to the console and to the form's text box
		InitializeComponent();
		_output = new MulticastTextWriter(new ConsoleTextWriter(), new TextBoxWriter(_outputTextBox));
		_knownWorkflowInstances = new List<Guid>();
		_cancelSubscription = _cancelSubscriptionCheckBox.Checked;

		// A subscription waits, warns, waits again and is then charged or cancelled, for as long as it is active
		var subscription = WorkflowBuilder
			.CreateBuilder<SubscriptionBag>()
			.WithName("Subscription")
			.Main(main => main
				.Execute(_ => _output.WriteLine("STARTING"))
				.While(bag => bag.Active, loop => loop
					.Delay(bag => TimeSpan.FromSeconds(bag.DurationSeconds - bag.WarningSeconds))
					.Execute(_ => _output.WriteLine("WARNING ABOUT TO CHARGE"))
					.Delay(bag => TimeSpan.FromSeconds(bag.WarningSeconds))
					.Execute(bag => {
						_output.WriteLine("PROCESS SUBSCRIPTION (CHARGE OR CANCEL)");
						bag.Active = !_cancelSubscription;
					})
				)
				.Execute(_ => _output.WriteLine("FINISHED"))
			)
			.OnError(_ => WorkflowErrorAction.Suspend)
			.Build();

		// Workflow1 has its three steps as methods of this form
		var workflow1 = WorkflowBuilder
			.CreateBuilder<TestBag>()
			.WithName("Workflow1")
			.Main(main => main
				.Execute(Step1Async)
				.Execute(Step2Async)
				.Execute(Step3Async)
			)
			.OnError(_ => WorkflowErrorAction.Suspend)
			.Build();

		// Workflow2 has the same three steps written inline
		var workflow2 = WorkflowBuilder
			.CreateBuilder<TestBag>()
			.WithName("Workflow2")
			.Main(main => main
				.Execute(bag => RunStepAsync(bag, 1))
				.Execute(bag => RunStepAsync(bag, 2))
				.Execute(bag => RunStepAsync(bag, 3))
			)
			.OnError(_ => WorkflowErrorAction.Suspend)
			.Build();

		// The orchestrator announces every stored unit of work, which shows where an instance is and when it was suspended
		_storeFolder = Tools.FileSystem.GetTempEmptyDirectory(true);
		_orchestrator = new WorkflowOrchestrator(new GuidFileStore(_storeFolder));
		_orchestrator.AddWorkflow(subscription);
		_orchestrator.AddWorkflow(workflow1);
		_orchestrator.AddWorkflow(workflow2);
		_orchestrator.WorkflowChanged += (id, status, step) => _output.WriteLine($"{id}: {status} at step {step}");
		_running = _orchestrator.RunAsync();
	}

	/// <summary>Reads from the radio buttons which step of the test workflows fails, where 0 is none.</summary>
	public void SetErrorStep() {
		if (_noErrorRadioButton.Checked)
			_errorStep = 0;
		else if (_step1RadioButton.Checked)
			_errorStep = 1;
		else if (_step2RadioButton.Checked)
			_errorStep = 2;
		else if (_step3RadioButton.Checked)
			_errorStep = 3;
	}

	/// <summary>
	/// Stops the orchestrator before the form closes. The first request to close is put off until the orchestrator has closed its
	/// files, and the form keeps handling messages meanwhile, so a step that is writing to the text box can finish.
	/// </summary>
	protected override async void OnFormClosing(FormClosingEventArgs e) {
		// The request this method makes itself, once the orchestrator has stopped, closes the form
		base.OnFormClosing(e);
		if (_stopped || e.Cancel)
			return;
		e.Cancel = true;

		// A request made while the orchestrator is stopping is only put off, because the first one is already waiting for it
		if (_stopping)
			return;
		_stopping = true;

		// The session's folder can go once its files are closed. A failure of the orchestrator is shown and does not keep the form open.
		_orchestrator.NotifyShutdown();
		try {
			await _running;
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
		_stopped = true;
		Tools.Exceptions.ExecuteIgnoringException(() => Tools.FileSystem.DeleteDirectory(_storeFolder));
		Close();
	}

	// Starts an instance of a workflow and notes its ID for View Workflows. The start writes the instance's file on the calling thread, so it
	// is made from a worker.
	private async Task StartWorkflowAsync(string name, object state) {
		try {
			var id = await Task.Run(() => {
				_orchestrator.StartWorkflow(name, state, out var newID);
				return newID;
			});
			_knownWorkflowInstances.Add(id);
			await _output.WriteLineAsync($"New Workflow Instance: {id}");
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	// The first step of Workflow1.
	private Task Step1Async(TestBag bag)
		=> RunStepAsync(bag, 1);

	// The second step of Workflow1.
	private Task Step2Async(TestBag bag)
		=> RunStepAsync(bag, 2);

	// The third step of Workflow1.
	private Task Step3Async(TestBag bag)
		=> RunStepAsync(bag, 3);

	// One step of a test workflow. It announces itself, fails when the user chose this step, waits when the user asked for a delay and
	// announces its end.
	private async Task RunStepAsync(TestBag bag, int step) {
		await _output.WriteLineAsync($"{bag.Label}: Step {step} Started:");
		if (_errorStep == step)
			throw new InvalidOperationException($"{bag.Label}: Step {step} error");
		if (_delay)
			await Task.Delay(2000);
		await _output.WriteLineAsync($"{bag.Label}: Step {step} Ended:");
	}

	#region Handlers

	// The subscription workflow reads the choice at the end of each period.
	private void _cancelSubscriptionCheckBox_CheckedChanged(object sender, EventArgs e)
		=> _cancelSubscription = _cancelSubscriptionCheckBox.Checked;

	// Starts a subscription with the default periods.
	private async void _subscriptionButton_Click(object sender, EventArgs e)
		=> await StartWorkflowAsync("Subscription", new SubscriptionBag());

	// Starts Workflow1 with a label that tells its output apart from that of other instances.
	private async void _test1Button_Click(object sender, EventArgs e)
		=> await StartWorkflowAsync("Workflow1", new TestBag { Label = $"Workflow1 #{++_testWorkflowsStarted}" });

	// Starts Workflow2 with a label that tells its output apart from that of other instances.
	private async void _test2Button_Click(object sender, EventArgs e)
		=> await StartWorkflowAsync("Workflow2", new TestBag { Label = $"Workflow2 #{++_testWorkflowsStarted}" });

	// Prints the stored record of every instance started in this session.
	private async void _viewWorkflowsButton_Click(object sender, EventArgs e) {
		try {
			// An instance that has completed or was terminated is no longer stored
			foreach (var id in _knownWorkflowInstances.ToArray()) {
				var info = await _orchestrator.GetWorkflowInfoAsync(id);
				await _output.WriteLineAsync(
					info == null
						? $"ID: {id} has ended and is no longer stored"
						: $"ID: {info.ID} Workflow: {info.WorkflowName} Version: {info.WorkflowVersion} Step: {info.Step} ({info.StepName}) Status: {info.Status} " +
						  $"Attempt: {info.Attempt} Started: {info.StartedOn:u} Updated: {info.UpdatedOn:u} Due: {info.DueTime:u} History: {info.History.Length} records"
				);
			}
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	// No step fails.
	private void _noErrorRadioButton_CheckedChanged(object sender, EventArgs e)
		=> SetErrorStep();

	// Step 1 fails.
	private void _step1RadioButton_CheckedChanged(object sender, EventArgs e)
		=> SetErrorStep();

	// Step 2 fails.
	private void _step2RadioButton_CheckedChanged(object sender, EventArgs e)
		=> SetErrorStep();

	// Step 3 fails.
	private void _step3RadioButton_CheckedChanged(object sender, EventArgs e)
		=> SetErrorStep();

	// Asks for the ID of a suspended instance and resumes it.
	private async void _resumeWorkflow_Click(object sender, EventArgs e) {
		try {
			// The ID is the one the output shows for the suspended instance
			var (accepted, workflowID) = await EnterTextDialog.ShowAsync(this, "Resume Workflow", "Enter WorkflowID");
			if (!accepted)
				return;
			await _orchestrator.ResumeWorkflowAsync(Guid.Parse(workflowID.Trim()));
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	// The steps of the test workflows read the choice when they run.
	private void _2SecDelayCheckbox_CheckedChanged(object sender, EventArgs e)
		=> _delay = _2SecDelayCheckbox.Checked;

	#endregion

	#region Inner Types

	/// <summary>The state of a subscription workflow.</summary>
	public class SubscriptionBag {

		/// <summary>How many seconds before a charge the subscriber is warned.</summary>
		public int WarningSeconds { get; set; } = 1;

		/// <summary>How many seconds one period of the subscription lasts.</summary>
		public int DurationSeconds { get; set; } = 5;

		/// <summary>True while the subscription continues. The last step of each period clears it when Cancel Subscriptions is checked.</summary>
		public bool Active { get; set; } = true;

		/// <summary>How many times the subscription was charged.</summary>
		public int TimesCharged { get; set; } = 0;
	}

	/// <summary>The state of a test workflow.</summary>
	public class TestBag {

		/// <summary>What the instance's steps call it in the output.</summary>
		public string Label { get; set; }
	}

	#endregion
}
