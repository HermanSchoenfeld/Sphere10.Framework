# Workflow Tester

A Windows Forms tool for trying [workflows](../../src/Sphere10.Framework.Data/Workflow/README.md) of `Sphere10.Framework.Data` (namespace `Sphere10.Framework.Data.Workflow`) interactively, including step failures, suspension and resumption.

The form runs a `WorkflowOrchestrator` with three workflows and writes their progress to its output box and to the console. **Test1** starts `Workflow1`, whose three steps are methods of the form. **Test2** starts `Workflow2`, whose three steps are inline asynchronous delegates. **Subscription** starts a loop that waits, prints a charge warning and waits again. At the end of each pass the loop continues unless **Cancel Subscriptions** is checked. The orchestrator's `WorkflowChanged` event prints the status and step of an instance after each of its stored units of work, with the instance's ID.

The **Workflow Error Source** group makes step 1, 2 or 3 throw an `InvalidOperationException`. Every workflow suspends on an error, and **Resume Workflow** asks for a workflow ID and resumes it. **2 second delay at step** adds a two-second wait to each step of the test workflows. **View Workflows** prints the stored record of every instance started in this session, and says so when an instance has ended and is no longer stored. The orchestrator keeps each workflow in an Object Space file of its own in a temporary folder, which the form deletes when it closes, so workflow state ends with the session.

## Build and run

The project targets `net11.0-windows`, so it needs the .NET 11 SDK, and references `Sphere10.Framework`, `Sphere10.Framework.Application`, `Sphere10.Framework.Windows`, `Sphere10.Framework.Windows.Forms` and `Sphere10.Framework.Data`. Neither `src/Sphere10.Framework (Win).sln` nor `src/Sphere10.Framework (CrossPlatform).sln` includes it, so no solution build checks that it still compiles. To try it, run the project file directly from the repository root:

```powershell
dotnet run --project utils/Sphere10.Framework.Utils.WorkflowTester -c Release -p:BuildRevision=0
```

<!-- domains:begin -->
## Domains

Every folder of `Sphere10.Framework.Utils.WorkflowTester` is a domain with its own README, which lists all of its public types.

| Domain | What it provides | Source |
|---|---|---|

### Project root

Types declared in the project folder itself:

| Type | Kind | Purpose |
|---|---|---|
| [`WorkflowTestForm`](WorkflowTestForm.cs) | class | Main window of the tester. It runs a `WorkflowOrchestrator` with a subscription workflow and two step workflows, starts and resumes instances of them, lets the user choose a step that fails and writes what the workflows do to a text box and to the console. |
<!-- domains:end -->

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`WorkflowTestForm`](WorkflowTestForm.cs) | partial class | Main window that runs the orchestrator, builds the three workflows in its constructor, starts and resumes instances, selects the failing step and prints the stored record of each instance. |
| [`WorkflowTestForm.SubscriptionBag`](WorkflowTestForm.cs) | nested class | State of the `Subscription` workflow, with its warning and duration seconds, active flag and charge count. The workflow loops through a warning delay and a charge-or-cancel decision while the subscription is active. |
| [`WorkflowTestForm.TestBag`](WorkflowTestForm.cs) | nested class | State of `Workflow1` and `Workflow2`, which holds the label an instance's steps print. Both workflows run three steps in order. |
