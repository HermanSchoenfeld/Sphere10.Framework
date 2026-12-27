# Workflows

Durable workflows for Sphere10 Framework. A workflow is written once with a fluent builder, and an orchestrator runs any number of instances of it. Every instance is an Object Space file of its own, and every start, step and trigger is one transaction, so a process that stops at any moment loses at most the units of work in progress. Use it for work that waits for days between steps and has to survive restarts: subscriptions, purchases, reminders and retries.

## Reference

```xml
<PackageReference Include="Sphere10.Framework.Data" />
```

The workflows are part of [Sphere10.Framework.Data](../README.md), in the namespace `Sphere10.Framework.Data.Workflow`. In a source checkout, reference `src/Sphere10.Framework.Data/Sphere10.Framework.Data.csproj`. They build on [Object Spaces](../../Sphere10.Framework/ObjectSpaces/README.md), on the `GuidFileStore` of the [file stores](../FileStore/README.md) and on [Stateless](https://github.com/dotnet-state-machine/stateless).

Up to Framework 3.2.9 they were the package `Sphere10.Framework.Workflow`, in the namespace of the same name. A folder written by that package opens unchanged, as [Storage](#storage) describes.

## A workflow

A workflow has a state class, a `Main` block and optionally commands, triggers and an error handler. Each step receives the instance's state.

```csharp
var subscription = WorkflowBuilder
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
		.Call("Cancel")
	)
	.OnError(exception => WorkflowErrorAction.Suspend)
	.Build();
```

`Build()` checks the workflow, numbers its steps from 1 in the order they are written and returns a `WorkflowDefinition<TState>`. `GetStepListing()` prints the numbered steps and `ToMermaid()` exports the workflow as a flowchart.

## Running workflows

```csharp
var orchestrator = new WorkflowOrchestrator(new GuidFileStore(folder));
orchestrator.AddWorkflow(subscription);
var running = orchestrator.RunAsync(cancel);

orchestrator.StartWorkflow(SubscriptionTrigger.New, new WorkflowData { UserID = 1, ProductID = 2, Active = true }, out var id);
await orchestrator.FireTriggerAsync(id, SubscriptionTrigger.Cancelled);
await orchestrator.GetWorkflow(id).FireTriggerAsync(SubscriptionTrigger.ConfirmCancel);

orchestrator.NotifyShutdown();
await running;
```

| Member | Purpose |
|---|---|
| `AddWorkflow(definition)` | Adds a workflow, before `RunAsync`. Several versions of one workflow can be added, and an instance runs on the version it was started on. |
| `RunAsync(cancel)` | Claims the folder, reads the schedule and runs instances as they fall due. The task completes after cancellation or `NotifyShutdown`, and fails when another orchestrator already runs over the folder. |
| `Started` | A task that completes with the `StartupReport` once the instances are on the schedule, and fails when the orchestrator cannot run. A host awaits it after `RunAsync`, so that the failure stops the host's own start. |
| `StartWorkflow(trigger, state, out id)` | Starts an instance of the workflow whose `OnTrigger` blocks use the trigger's enum type. The trigger is recorded and selects nothing else. |
| `StartWorkflow(name, state, out id)` | Starts an instance by workflow name. Of several versions the latest starts. |
| `FireTriggerAsync(id, trigger)` | Fires a trigger at an instance, completes after the commit and tells whether it was accepted. `GetWorkflow(id).FireTriggerAsync(trigger)` is the same call. |
| `GetWorkflow(id)` | Gives a `WorkflowHandle`, which loads nothing. |
| `ResumeWorkflowAsync(id)`, `TerminateWorkflowAsync(id)` | Puts a suspended instance back on the schedule, or deletes an instance. |
| `GetWorkflowInfoAsync(id)`, `GetWorkflowsAsync(status)` | Describe stored instances as `WorkflowInstanceInfo` copies, for screens and reports. They wait for no step. |
| `ReadStateAsync<TState, TResult>(id, reader)` | Reads from a fresh copy of an instance's state and returns what the reader made of it. |
| `ImportFrom(previous, convertState)` | Copies the instances of another folder into this one, for a state class whose members have changed. |
| `NotifyShutdown()` | Lets the units of work in progress commit and closes every file. The task of `RunAsync` then completes. |
| `WorkflowChanged` | Raised after each committed unit of work, with the instance's ID, status and step. |
| `MaxConcurrentInstances` | How many instances run their steps at the same time, those that await included. The default is the number of processors and at least four. |
| `StartupReport`, `Logger`, `MaxMemory` | What the start found, where the orchestrator logs, and the page cache budget of one open instance. |

## Builder verbs

| Verb | Where | Purpose |
|---|---|---|
| `WithName`, `WithVersion`, `WithHistoryLimit` | workflow | The name and version stored with every instance, and how many history records an instance keeps (50 by default). |
| `Main(block)` | workflow | The steps an instance runs from start to end. |
| `Command(label, block)` | workflow | A block that `Call(label)` runs to its end inside the calling step's transaction. |
| `OnTrigger(trigger, block)` | workflow | A block that runs when the trigger is fired at an instance. The instance stays where it was, unless a `While` around it no longer holds. |
| `OnError(handler)` | workflow | Decides what a failed step leads to: `WorkflowErrorAction.Suspend`, `RetryAfter(interval)` or `Terminate`. Without a handler the instance is suspended. |
| `Execute(method)` | block | Runs a method on the state. The method may be synchronous or asynchronous and may return a `StepResult`. |
| `Delay(duration)` | `Main` only | The instance sleeps until the time has passed. |
| `If(condition, block)`, `While(condition, block)` | block | Runs the inner steps when, or for as long as, the condition holds. |
| `Call(label)` | block | Runs a command. |
| `Label(label)`, `GoTo(label)`, `GoToIf(condition, label)`, `LabelOf(label)` | block | Named positions inside a block, jumps to them and the step number of a label. |

Each verb that creates a step takes an optional `statelessBuilder` callback, which receives the Stateless configuration of that step for entry and exit hooks and extra transitions. A step method returns `StepResult.Next` (the default), `StepResult.Complete`, `StepResult.GoTo(label)`, `StepResult.RunAgainAfter(delay)` or `StepResult.RunAgainAt(time)`. The last two are for steps of `Main`.

## Units of work

| Unit | What it stores |
|---|---|
| `StartWorkflow` | The new instance with its state and its first history record. No step runs. |
| One step of `Main` | What the step changed and where the instance rests next. A `Call` includes the whole command. |
| `FireTriggerAsync` | The whole trigger block, and the move out of a `While` whose condition it ended. |
| The last step | The end of the instance, whose file is then deleted. |

A step that throws is rolled back. The instance is then read again, the error is recorded in its history and the error handler's answer is stored. A trigger block that throws is rolled back as a whole, and `FireTriggerAsync` throws its exception.

### The loop

`RunAsync` is a loop that starts the instances that are due, stores what changed in the schedule and awaits the next due time or a change. It has no thread of its own, so an orchestrator whose instances all sleep costs one timer. It neither blocks its caller nor comes back to the caller's thread, which lets a user interface run one.

A step runs on the thread pool, without a synchronization context and without what the caller's flow carries, such as a database session. A step that awaits occupies no thread, and its instance's file stays open until the step has ended. A step that computes or blocks occupies one pool thread for as long as it does, so prefer asynchronous steps for anything that waits.

### Running side by side

Different instances run their steps at the same time, up to `MaxConcurrentInstances`. The units of work of one instance run one after the other, so a step and a trigger never meet in one instance. `StartWorkflow` writes the new instance's file on the calling thread and waits for nothing. `FireTriggerAsync`, `ResumeWorkflowAsync`, `TerminateWorkflowAsync` and `ReadStateAsync` wait for the step in progress of the instance they are about, and for no other. `GetWorkflowInfoAsync` and `GetWorkflowsAsync` wait for no step, because the unit of work at the head of an instance's line says what it read as soon as it has read it. One workflow object serves all of its instances, so what its methods share outside the state has to be safe to use from several threads.

Each instance has a line of the units of work and calls that want it. An `AsyncSynchronizedGate` admits them one at a time, and the line's head carries what it read for those who only describe the instance. The orchestrator's own state sits under `SynchronizedObject` scopes and a `SynchronizedDictionary` of the instances, and the loop waits on an `AsyncAutoResetEvent`. None of these scopes is held across an `await`.

A `StartWorkflow` made by a step or a trigger block joins that unit of work, on whatever thread the work is by then. The new instance comes into being when the unit commits and is dropped when the unit fails. Every other call could wait for a unit of work, so it is refused from a step with an `InvalidOperationException`.

An orchestrator that does not run still takes `StartWorkflow`. The instance is stored, and the next orchestrator that runs over the folder runs it. The other calls are refused until `RunAsync`.

## Storage

The folder of the `GuidFileStore` holds everything.

| File | What it is |
|---|---|
| `5d/90e1c6...` | One instance, named by its ID. The store puts the first two digits into the folder name. |
| `scheduler.db` | The schedule, with one job per sleeping instance. |
| `orchestrator.lock` | Keeps a second orchestrator from running over the folder. It exists while one runs. |

An instance's file is an Object Space with two dimensions. `WorkflowInstance<TState>` holds the record with its history, and the state class holds the state as a raw object. The space is built with `CompareAtFlush`, so a state class needs no dirty flag. A file is open only while its instance is worked on or read, and the instance leaves memory when it is closed. An instance that ends is deleted with its file, so the folder holds only workflows that still live.

The schedule is an Object Space of the orchestrator's own. A job says which instance sleeps, at which step and until when. Its rule is that an instance has a stored job exactly while it sleeps and nobody works on it. The job is taken out and that is committed before the instance's file is opened for a unit of work, and it is put back when the instance sleeps again. A start therefore trusts the jobs and opens none of those files. It reads the files that have no job, which are the instances that were due, suspended, new or being worked on when the process stopped. The instances stay the truth, so a `scheduler.db` that is missing or cannot be read is made again from their files.

In memory the schedule is a list of the active instances, sorted by when they are due, which names each by its ID. The loop awaits the first of them.

Each instance's record stores the layout it was written with, which names the classes of the record and the state with their namespaces and members. An instance runs only with a workflow whose layout is the same. A file written before the workflows moved into Sphere10.Framework.Data names the library's own classes in the namespace `Sphere10.Framework.Workflow`, and those names are read as the current ones. The classes of a product keep their names, so renaming a state class or its namespace changes the layout like any other change of its members.

### Failures

- A process that stops during a unit of work leaves the instance as it was before the unit, and the next start runs the step again.
- An instance started by a step has a file of its own, which one transaction cannot cover together with the step's. The new file is written first and names the unit of work that started it. The start counts once that unit has committed, and the next start deletes a file whose unit never did.
- A file that cannot be read at the start is logged, listed in `StartupReport.UnreadableInstances` and left as it is. Every other instance runs. A file that cannot be opened when its instance is due is tried again after ten seconds, then less and less often.
- A suspended instance stays until `ResumeWorkflowAsync` or `TerminateWorkflowAsync`. An instance whose workflow was not added, or whose workflow has other steps than those it was started on (its `StepFingerprint` differs), is suspended when it is next due and cannot be resumed until its workflow is back.

### Changed state classes

Each instance stores the members its state class had when it was started. An instance whose class has other members now cannot be read into it, so it is suspended when it is next due, and every other workflow runs on. To carry such instances over, copy the folder before running:

```csharp
var previous = new WorkflowOrchestrator(new GuidFileStore(oldFolder));
previous.AddWorkflow(subscriptionAsItWas);

var next = new WorkflowOrchestrator(new GuidFileStore(newFolder));
next.AddWorkflow(subscription);
next.AddWorkflow(purchase);
var copied = next.ImportFrom(previous, state => state is OldData old ? new WorkflowData { UserID = old.User } : state);
```

`previous` has the workflows and state classes the old folder was written with. Each instance keeps its ID, position, status, times and history. The converter is optional and gives the state an instance continues with. A copy that was interrupted can be called again and leaves out what is already there.

## Constraints

- The folder belongs to one orchestrator at a time and to nothing else. Back it up as a whole while the orchestrator is stopped.
- The caller owns the `GuidFileStore` and disposes it after the orchestrator has stopped.
- A step that waits on a slow service counts towards `MaxConcurrentInstances` for as long as it waits. Bound such waits, and raise the number when many steps wait at once.
- Stored step numbers follow the order in which a workflow is written. Give a changed workflow a new version and keep the old version added for as long as instances of it exist.
- `Delay` and the `RunAgain` results are for steps of `Main`, because a command and a trigger block run to their end in one transaction.
- A `WorkflowChanged` handler runs after the commit where the work was done, side by side with handlers for other instances. The instance's next step waits for it. It may call any member of the orchestrator.
- Times are UTC. `StepResult.RunAgainAt` converts a local time and takes a time without a kind as UTC.

## Tests

```powershell
dotnet test tests/Sphere10.Framework.Data.Tests/Sphere10.Framework.Data.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~Sphere10.Framework.Data.Tests.Workflow"
```

The [tests](../../../tests/Sphere10.Framework.Data.Tests/Workflow) cover the builder, the engine, triggers, the subscription demo, the orchestrator with restarts, interrupted work and concurrent instances, the stored schedule, the import, and a folder written by the first build of the library (`Workflow/Fixtures/workflows-build1`), which every later build has to open. That folder was written by the package `Sphere10.Framework.Workflow`, so its tests also prove that the former names of the library's classes are read.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`WorkflowBuilder`](WorkflowBuilder.cs) | static class | `CreateBuilder<TState>()`, and the numbers of the root step (0) and the end of a block (-1). |
| [`WorkflowBuilder<TState>`](WorkflowBuilder.cs) | class | Fluent builder of a workflow: name, version, `Main`, commands, triggers, error handler and `Build`. |
| [`WorkflowBlockBuilder<TState>`](WorkflowBlockBuilder.cs) | class | Fluent builder of the steps of one block. |
| [`WorkflowDefinitionBase`](WorkflowDefinitionBase.cs) | abstract class | What every built workflow has whatever its state class: name, version, fingerprint, triggers and listings. The orchestrator works through it. |
| [`WorkflowDefinition<TState>`](WorkflowDefinition.cs) | class | A built workflow. Its parts are the [engine](WorkflowDefinition.Engine.cs), which applies it to Stateless machines, and the [storage side](WorkflowDefinition.Storage.cs). |
| [`WorkflowOrchestrator`](WorkflowOrchestrator.cs) | class | Runs workflows over a file store. Its parts are the [work](WorkflowOrchestrator.Work.cs) and the [store](WorkflowOrchestrator.Store.cs). |
| [`WorkflowHandle`](WorkflowHandle.cs) | class | An instance's ID with `FireTriggerAsync`. |
| [`WorkflowInstance<TState>`](WorkflowInstance.cs) | class | The stored record of one instance: position, status, times and history. |
| [`WorkflowHistoryRecord`](WorkflowHistoryRecord.cs) | class | One unit of work in an instance's history. |
| [`WorkflowHistoryKind`](WorkflowHistoryKind.cs) | enum | Started, step, trigger, error or resumed. |
| [`WorkflowInstanceInfo`](WorkflowInstanceInfo.cs) | class | A copy of what an instance's record says, for screens, reports and tests. |
| [`WorkflowStartupReport`](WorkflowStartupReport.cs) | class | What an orchestrator found in its file store when it began to run. |
| [`WorkflowStatus`](WorkflowStatus.cs) | enum | Active, suspended, completed or terminated. |
| [`WorkflowTrigger`](WorkflowTrigger.cs) | enum | The builder's own triggers of the Stateless machine: `Run`, `Next` and `GoTo`. |
| [`StepResult`](StepResult.cs), [`StepResultKind`](StepResultKind.cs) | class, enum | What a step method asks its workflow to do next. |
| [`WorkflowErrorAction`](WorkflowErrorAction.cs), [`WorkflowErrorActionKind`](WorkflowErrorActionKind.cs) | class, enum | What an error handler asks for after a failed step. |
