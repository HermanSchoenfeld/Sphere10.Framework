# Synchronous and asynchronous implementation hierarchies

When an abstraction supports both synchronous and asynchronous execution, expose
both operations and choose the implementation direction through inheritance.
The chosen operation is the primitive: the concrete implementation supplies its
real work, and a directional base adapts the other API to that primitive.

## Cancellation belongs to asynchronous operations

Synchronous methods that conduct operations must not accept CancellationToken,
whether public, protected, internal or private. Remove that parameter for the
synchronous operation or expose the cancellable operation as a task-returning
`...Async` method. Apply the rule to implementations, helpers, interfaces and
decorators rather than fixing only the visible entrypoint. A synchronous method
does not become an asynchronous contract because it checks a token or wraps a
blocking wait. Task/ValueTask completion must represent the actual operation.

Constructors may accept a token when storing operation state for later async
execution; they must not perform cancellable IO as a constructor side effect.
A synchronous worker checkpoint can be supplied as an Action that consults the
owning async operation's state. Native synchronous calls may still run inside the
async worker with checkpoints between calls; a token cannot interrupt a native
call whose API provides no cancellation mechanism.

Existing older blocking APIs are references for their execution direction,
not permission to reproduce synchronous CancellationToken signatures. Preserve
external contracts unless their migration is in scope; use this rule for new
and updated operation methods.

## Asynchronous methods perform asynchronous work

An `...Async` method does asynchronous work. Its body awaits, or returns the task
of, operations that are themselves asynchronous: stream, file, network, XML
reader and writer, database and similar APIs. Never write an `...Async` method
whose body is synchronous code wrapped in `Task.Run`, `Task.Factory.StartNew` or
`Task.FromResult`. Such a wrapper only moves blocking work to another thread. It
gives the method an asynchronous signature without an asynchronous
implementation, and it takes the scheduling decision away from the caller.

```csharp
// Wrong: synchronous work behind an asynchronous name.
public Task<AssemblyInfo> InspectAsync(string path) => Task.Run(() => Inspect(path));

// Right: expose the synchronous operation.
public AssemblyInfo Inspect(string path) {
	// Read and decode the file.
}

// Right: asynchronous work written with asynchronous APIs.
public async Task ExportAsync(string path, Stream destination, CancellationToken cancellationToken = default) {
	await using var source = File.OpenRead(path);
	await source.CopyToAsync(destination, cancellationToken);
}
```

When an operation has only synchronous work, expose the synchronous method and
nothing else. A caller that needs it off its own thread writes
`Task.Run(() => Tools.Foo.Operation(...))` at the call site, where the cost is
visible and the caller controls scheduling, batching and cancellation. When
asynchronous APIs exist for the underlying work, write the `...Async` method with
them; do not wrap the synchronous path.

A long synchronous operation lets its caller end it through a checkpoint, an optional
`Action` that it calls between its steps. The caller passes the token's check, and the
same token keeps work that has not started from starting:

```csharp
public WindowsDriveInfo[] GetDrives(bool probeNetworkDrives, Action checkpoint = null) {
	// Call checkpoint?.Invoke() between the drives.
}

var drives = await Task.Run(() => Tools.Windows.Drives.GetDrives(false, token.ThrowIfCancellationRequested), token);
```

Read what belongs to the caller's thread, such as a control's value, before the work is
scheduled. A screen or control is such a caller, and so is a data source that fetches
from synchronous work. Asynchronous work may be started on a worker with
`Task.Run(async () => ...)` when its first steps must not run on the caller's thread.
`AsynchronousMethodTests` in the WinForms test project fails when a public `...Async`
method of a library only schedules synchronous work, and lists what is exempt and why.

The directional adapter described below is the one exception. A `Sync...Base`
class implements the asynchronous half of a paired contract by scheduling its
synchronous primitive, once per abstraction, so that an interface declaring both
directions can be implemented from either. That adapter does not permit
`Task.Run` wrappers on utilities, tools, services or concrete classes.

## Directional implementation

The established architectural reference is
[`IRepository`](../../../src/Sphere10.Framework/Repository/IRepository.cs),
[`RepositoryBase`](../../../src/Sphere10.Framework/Repository/RepositoryBase.cs),
[`SyncRepositoryBase`](../../../src/Sphere10.Framework/Repository/SyncRepositoryBase.cs)
and [`AsyncRepositoryBase`](../../../src/Sphere10.Framework/Repository/AsyncRepositoryBase.cs).
Apply that structure to other paired APIs, including initializers, finalizers
and application lifecycle operations.

| Layer | Responsibility |
|---|---|
| `IFoo` | Declare both synchronous and asynchronous operations. |
| `FooBase` | Share invariants, state, events and common algorithms; leave both execution primitives abstract. |
| `SyncFooBase` | Leave the synchronous primitive abstract and implement the asynchronous adapter. |
| `AsyncFooBase` | Leave the asynchronous primitive abstract and implement the synchronous adapter. |
| Concrete implementation | Derive from the appropriate directional base and override its chosen primitive. |

A common base may implement derived operations in terms of other operations in
the same direction. For example, `RepositoryBase.Contains` delegates to `TryGet`,
and `ContainsAsync` delegates to `TryGetAsync`. Shared lifecycle orchestration
may also accept execution delegates while retaining a single owner for state,
coalescing and cleanup. The directional base still selects which primitive runs.

The following declarations are separate files named for each type; they are
shown together to explain the hierarchy.

```csharp
using System.Threading;
using System.Threading.Tasks;

public interface IWork {
	void Execute();

	Task ExecuteAsync(CancellationToken cancellationToken = default);
}

public abstract class WorkBase : IWork {
	public abstract void Execute();

	public abstract Task ExecuteAsync(CancellationToken cancellationToken = default);
}

public abstract class SyncWorkBase : WorkBase {
	public override Task ExecuteAsync(CancellationToken cancellationToken = default)
		=> Task.Run(Execute, cancellationToken);
}

public abstract class AsyncWorkBase : WorkBase {
	public override void Execute() => Task.ExecuteSyncOverAsync(() => ExecuteAsync());
}
```

The synchronous implementation overrides only `Execute()`. The asynchronous
implementation overrides only `ExecuteAsync(...)` and returns a task representing
all its work. Callers can use either API through `IWork`. Reuse the existing
directional base for the abstraction instead of repeating adapters in concrete
classes or introducing a helper class to choose the execution direction.

## Settings providers

The settings library follows the same direction split as
[`Disposable`](../../../src/Sphere10.Framework/Disposables/Disposable.cs),
[`SyncDisposable`](../../../src/Sphere10.Framework/Disposables/SyncDisposable.cs)
and [`AsyncDisposable`](../../../src/Sphere10.Framework/Disposables/AsyncDisposable.cs).
Use the existing provider bases rather than implementing bridge methods in every
provider or supplying execution adapters in `ISettingsProvider`.

| Layer | Settings responsibility |
|---|---|
| `ISettingsProvider` | Declares creation, existence, load, save, delete and clear in both directions. |
| `SettingsProviderBase` | Shares provider policies, provider-bound creation and notifications; leaves persistence directions abstract. |
| `SyncSettingsProviderBase` | Implements synchronous load/save wrappers around `LoadInternal` and `SaveInternal`; async calls schedule the complete synchronous operation. |
| `AsyncSettingsProviderBase` | Implements awaited load/save wrappers around `LoadInternalAsync` and `SaveInternalAsync`; sync calls start and join the complete async operation outside the caller's synchronization context. |

A synchronous provider implements synchronous `ContainsSetting`, `DeleteSetting`
and `ClearSettings` plus its protected load/save primitives. An asynchronous
provider implements their asynchronous counterparts plus its protected async
load/save primitives. Override the supplied-default load primitive when the
storage format can populate an existing typed settings object while preserving
omitted registration defaults. Keep encryption, ID/provider attachment and
notifications in the existing wrappers rather than duplicating them in storage.

[`DirectoryFileSettingsProvider`](../../../src/Sphere10.Framework.Application/Settings/DirectoryFileSettingsProvider.cs)
is sync-first; the circuit-scoped
[`BlazorSettingsProvider`](../../../src/Sphere10.Framework.Web.AspNetCore.Blazor/Application/Settings/BlazorSettingsProvider.cs)
is async-first. Both expose the full contract. Browser UI normally awaits its
provider and never blocks the renderer for settings IO. `NewSettingAsync` must
await automatic persistence when `AutoSaveNewSettings` is enabled; a returned
value or cache entry must not precede that acknowledgement. Decorators forward
creation and persistence in the caller's chosen direction.

Keep the `// Sync-over-async pattern` comment at each blocking adapter. Do not
replace it with a synchronous method that throws merely because the provider is
async-first, evaluate an async factory on the caller before sending its task to
a worker, or return before a pending primitive completes. The normal disposal
primitive names are `DisposeInternal` and `DisposeInternalAsync`.

## Adapter completion and cancellation

The sync-first asynchronous adapter returns the worker task. It must complete
only after the synchronous primitive finishes and must expose its failure.
Passing a token to `Task.Run` can prevent work that has not started; it does not
interrupt a synchronous primitive already running. Asynchronous primitives pass
cancellation to the operations they await according to the operation's policy;
committed application shutdown continues cleanup even if a caller stops waiting.

The async-first synchronous adapter must wait for the entire asynchronous
primitive and propagate its failure. `Task.ExecuteSyncOverAsync`, a static
extension on `Task` in
[`TaskExtensions`](../../../src/Sphere10.Framework/Extensions/TaskExtensions.cs),
is the one way to write that bridge. It evaluates the async factory on a worker,
so the operation starts without capturing the caller's synchronization context,
then blocks until it completes and rethrows its own exception. Its `Task<T>`
overloads return the result, and the overloads that take a `CancellationToken`
stop the operation from starting once the token is cancelled. Running a wait on a
task already created on the caller does not undo that task's captured context.

Write every sync-over-async bridge through that method, as an expression-bodied
member where it is the whole body. Do not spell out `Task.Run(...)` with a join,
and do not mark the site with a comment.

Use the current
[`SyncApplicationInitializerBase`](../../../src/Sphere10.Framework.Application/Lifecycle/SyncApplicationInitializerBase.cs)
and [`AsyncApplicationInitializerBase`](../../../src/Sphere10.Framework.Application/Lifecycle/AsyncApplicationInitializerBase.cs)
as adapter examples;
[SyncApplicationFinalizerBase](../../../src/Sphere10.Framework.Application/Lifecycle/SyncApplicationFinalizerBase.cs)
and [AsyncApplicationFinalizerBase](../../../src/Sphere10.Framework.Application/Lifecycle/AsyncApplicationFinalizerBase.cs)
follow the same structure. The loadable, saveable, persistable, transactional,
repository and text-writer adapters use the same shape with the
[`TaskExtensions`](../../../src/Sphere10.Framework/Extensions/TaskExtensions.cs)
bridge: `Task.ExecuteSyncOverAsync(() => OperationAsync())` and
`Task.ExecuteSyncOverAsync(() => QueryAsync())`. `WaitSafe` and `ResultSafe` join
a task that is already running: they block until it completes and rethrow its own
exception rather than an `AggregateException`, and their token overloads end only
the wait. They cannot undo a context that task captured when it started.

Keep these rules explicit:

- Declare paired execution primitives in the interface and common base; put
  execution adapters in the directional bases.
- Do not select sync versus async execution with a boolean mode on the common
  base or silently make one direction a default there.
- Do not make both directions forward to each other; that creates recursion.
- Do not use `async void`, discard an operation's task, or return
  `Task.CompletedTask` while its asynchronous work remains pending.
- Keep notification hooks and lifecycle state in the shared layer. If a paired
  work hook selects execution direction, adapt it in the corresponding
  directional base too.

## Disposal and platform integration

Disposal follows the implementation's chosen direction. The abstract
[`Disposable`](../../../src/Sphere10.Framework/Disposables/Disposable.cs) root
owns the shared class disposal template. Class owners inherit from the abstract
[`SyncDisposable`](../../../src/Sphere10.Framework/Disposables/SyncDisposable.cs)
or [`AsyncDisposable`](../../../src/Sphere10.Framework/Disposables/AsyncDisposable.cs)
and override their chosen managed-cleanup primitive. Keep these adapters in the
directional bases instead of repeating them in concrete owners or composing a
base through a property. Small resource-cleanup structs continue to implement
`IScope` directly; see [resource scopes](resource-scopes.md#class-owners). Their
`DisposeAsync` runs the synchronous cleanup in the calling thread and returns a
completed task. It never schedules the cleanup on a worker.

`SyncDisposable` leaves `DisposeInternal()` abstract. Its default
virtual async adapter schedules that work with `Task.Run` and returns its
completion and failure. Platform bases can specialize the execution location
while retaining the same cleanup primitive. `SyncRepositoryBase` and
`SyncApplicationBase` use the same execution direction. Calling synchronous
cleanup inline and returning a completed
`ValueTask`, including an `async` method without an await, still blocks the
caller and is not this adapter.

`AsyncDisposable` leaves `DisposeInternalAsync()` abstract. Its sealed
synchronous adapter invokes that factory inside `Task.Run`, outside the
caller's synchronization context, then joins the complete operation and
propagates its failure. Convert the returned `ValueTask` with `AsTask()` once
inside that worker factory. Moving only the wait to a worker does not repair
an operation already started on the caller's context.

[`ContextScope`](../../../src/Sphere10.Framework/Scopes/ContextScope/ContextScope.cs)
inherits `Disposable` and retains its sequential successful-disposal guard.
It overrides the public virtual entrypoints to restore caller-side ambient
context before delegating to the base template. Its `DisposeAsync()` override
is a non-async front end, preserving that restoration through class, base and
interface references without adding disposal state.

[`SynchronizedRepository`](../../../src/Sphere10.Framework/Repository/SynchronizedRepository.cs)
is a sync-first owning wrapper. Its async disposal schedules the existing
virtual `Dispose()` on a worker. Nested wrappers acquire and release their
write scopes on that same worker under the configured recursion policy,
retaining the lock until owned cleanup completes. An async-first inner
repository's synchronous disposal bridge joins its full cleanup operation.
The ownership primitive used by this wrapper is the child's `Dispose()`.

[`FragmentedStream`](../../../src/Sphere10.Framework/Streams/FragmentedStream.cs)
also schedules virtual `Dispose()` for async disposal, preserving subclass
`Close()` and `Dispose(true)` cleanup. The synchronous primitive disposes an
`IDisposable` provider once during that operation, including providers that
also implement `IAsyncDisposable`. An async-only provider is awaited after
the worker completes.

[`SyncApplicationBase`](../../../src/Sphere10.Framework.Application/UI/SyncApplicationBase.cs)
and [`AsyncApplicationBase`](../../../src/Sphere10.Framework.Application/UI/AsyncApplicationBase.cs)
apply the pattern to initialization, finalization, exit and owned cleanup. Their
neutral `ApplicationBase` owns once-only state, notifications, pending-operation
coalescing and resource ownership. Adapters must preserve those semantics and
must not report success before tasks and cleanup finish. Application task
inventories remain protected implementation details, rather than public
interface properties. See the
[application lifecycle documentation](../../../src/Sphere10.Framework.Application/README.md#application-initialization-and-shutdown)
for its cancellation and shutdown policies.

The exit pair and its `ConfirmExit`, `CanExit` and `OnExit` work hooks also leave
both directions abstract in the neutral application base. A sync-first exit
calls its boolean hooks and synchronous finalization; an async-first exit
awaits its task-returning hooks and finalization. Adapting the public exit pair
must happen in the directional bases, just as for initialization. Sharing a
pending-operation coordinator does not permit a neutral synchronous method to
forward to the asynchronous public operation.

Distinguish that execution choice from an async-only collaborator. Existing
screen-host and block permission contracts expose only asynchronous guards.
`SyncApplicationBase.CanExit` explicitly waits for those collaborators while
retaining synchronous confirmation, completion and finalization. It starts each
guard factory outside the caller's context and waits with its permission token,
so cancellation or force can release that wait even if the collaborator ignores
the token. It still uses
[ApplicationScreenHost.CanNavigateAsync](../../../src/Sphere10.Framework.Application/UI/ApplicationScreenHost.cs)
and its serialized guard over every retained screen;
replacing that check with dirty flags or checking only the active screen would
weaken the contract. Override the synchronous permission hook when supplying
genuinely synchronous permission work. A synchronous confirmation or task already
running cannot be interrupted merely by passing a token to its `Task.Run`
adapter; platform cancellation support must be explicit.

UI adapters must respect their dispatcher. A worker bridge does not make UI
operations safe on a worker, and blocking a dispatcher needed by a pending task
can deadlock. Prefer awaited calls on UI execution paths.
Keep platform dispatch in the owning UI implementation; general disposable
bases do not need creator-thread IDs or UI context machinery.
The abstract
[`WinFormsSyncDisposableBase`](../../../src/Sphere10.Framework.Windows.Forms/Misc/WinFormsSyncDisposableBase.cs)
specializes the sync-first async hook for rendering, highlight, screen-transition,
hot-key and wizard owners. It captures their WinForms context in one place.
Synchronous cleanup remains inline on the calling UI thread and leaves queued
callbacks pending. Async cleanup posts the same primitive to that context and
returns a completion source representing its success or failure. The shared
base supplies this execution policy without per-owner `Send` wrappers, thread
tracking or async completion boilerplate; it requires a live dispatcher.
Native monitor/read/write acquisitions cannot move between threads. Their
scopes require synchronous disposal and reject async disposal before cleanup;
use a thread-neutral admission primitive for work that must span an await.
[`Application`](../../../src/Sphere10.Framework.Windows.Forms/Application/Application.cs)
starts lifecycle work on its owning UI thread, dispatches worker requests there,
and pumps UI messages at supported synchronous boundaries while waiting for the
same asynchronous operation. Tests for those boundaries must use a real
WinForms context and message loop. Blazor circuit lifecycle consumers await the
async-first application operations.

The native class derives from `AsyncApplicationBase`; its synchronous public
overrides wait for the same async operation through its own UI message pump.
This is the platform boundary required by its async implementation direction,
rather than a sync-first primitive. The shared
[direction tests](../../../tests/Sphere10.Framework.Application.Tests/UI/ApplicationLifecycleDirectionTests.cs)
and native [lifecycle tests](../../../tests/Sphere10.Framework.Windows.Forms.Tests/ApplicationLifecycleTests.cs)
exercise those distinct contracts.

## Default interface projections

Default interface projections follow the separate
[interface bridge pattern](interface-bridges.md#default-interface-projections).

When extending a paired API, verify both public forms against a genuinely
pending operation, failure propagation, cancellation behavior and the chosen
disposal direction. Update implementations, decorators, registrations, demos
and documentation together so consumers use the intended primitive.
