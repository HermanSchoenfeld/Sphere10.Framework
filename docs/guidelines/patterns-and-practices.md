# Patterns and Practices

This is the task index for Sphere10's design and implementation practices. Read
the topics that apply to the work before choosing an implementation; read any
additional references selected by those topics. Re-evaluate the selection when
the task expands. A task can require several topics.

Use the [coding guide](code-styling.md) for formatting, naming, compiler conventions
and source headers. These topic files describe the implementation practices.

| Work being done | Read |
|---|---|
| Any framework implementation or change to its consumers | [Framework reuse and adoption](patterns/framework-reuse.md) |
| Splitting or reorganizing a substantial class by responsibility | [Aspect-oriented partial classes](patterns/partial-classes.md) |
| Choosing interfaces, abstract bases, concrete products or decorators | [Type hierarchies](patterns/type-hierarchies.md) |
| Adding or changing EventHandlerEx contracts, notification hooks, subscriptions or asynchronous event consumers | [Event notifications and template hooks](patterns/type-hierarchies.md#event-notifications-and-template-hooks) |
| Adapting typed serializers, collections, data sources, caches or comparers to another representation | [Projection adapters](patterns/projections.md) |
| Any `...Async` method, paired synchronous/asynchronous APIs, adapters or disposal | [Sync/async implementation hierarchies](patterns/sync-async.md) |
| External command-line tool wrappers, ProcessSentry or Sentry versus native utility ownership | [Process Sentries](patterns/process-sentries.md) |
| Deferred, lazy, reloadable, background-fetched or projected values | [Futures and deferred values](patterns/futures.md) |
| Specialized interfaces projecting base properties | [Inline interface bridges](patterns/interface-bridges.md) |
| Application/plugin registration, ownership graphs, screens or contextual commands | [Application ownership and platform extensions](patterns/application-ownership.md) |
| Screen display, hiding, removal, subscriptions or workers shared across screens | [Application and screen lifetimes](patterns/application-ownership.md#application-and-screen-lifetimes) |
| WinForms forms, user controls, hosted screens or dialogs | [Designer-editable WinForms UI](patterns/winforms-designer.md) |
| Choosing native selectors, database connection controls, CRUD grids, editors or presentation controls | [Reusable WinForms control catalog](patterns/winforms-controls.md) |
| Building or comparing WinForms and Blazor grids or screen hosts | [Grids and screen hosts](patterns/grids-and-screen-hosts.md) |
| Windows/native API consumption or missing bindings | [Windows API facades](patterns/windows-interop.md) |
| Fluent configuration and nested builders | [Fluent builders](patterns/fluent-builders.md) |
| Selecting utilities, guards or cryptographic infrastructure | [Framework utilities](patterns/framework-utilities.md) |
| Capturing failures as data, optional operations or exception callbacks | [Exception execution and capture](patterns/framework-utilities.md#exception-execution-and-capture) |
| Serialization, binary layouts or endian-aware I/O | [Serialization](patterns/serialization.md) |
| Selecting extended lists, dictionaries, bidirectional maps, sets or collection decorators | [Collection selection and composition](patterns/collections.md) |
| Shared state, read/write locks, compound operations or synchronized enumeration | [Synchronization with read/write scopes](patterns/synchronization.md) |
| Live metric summaries without retaining sample history | [Statistics without history](patterns/stateless-statistics.md) |
| Repository CRUD, loading/saving, persistable state or transactional backends | [Repositories, persistence and transactions](patterns/persistence-and-transactions.md) |
| Graph storage, caches, clustered streams or storage comparers | [Collections and storage](patterns/collections-and-storage.md) |
| ObjectSpace schemas, identity, indexed CRUD, file transactions or configuration profiling | [Object spaces](patterns/object-spaces.md) |
| Data-source CRUD, paging or batch/single operations | [Data sources](patterns/data-sources.md) |
| Forms declared in XML or JSON, their binding, validation rules and messages, option sources, repeaters, submissions and stores | [Declarative forms](patterns/forms.md) |
| Remembered form/control preferences, grid paging/sorting or stable settings IDs | [Per-user form and control settings](patterns/user-ui-settings.md) |
| Native screen settings declarations, block/plugin preferences and model/UI lifecycle | [WinForms screen settings](patterns/winforms-screen-settings.md) |
| Application logging, sinks or logger decorators | [Logging](patterns/logging.md) |
| Acquisition, cleanup, locking, transactions or disposal scopes | [Resource scopes](patterns/resource-scopes.md) |
| Background jobs or schedules | [Scheduling](patterns/scheduling.md) |
| Dependency/runtime/host upgrades or changes to startup, resource loading or cache construction | [Startup memory regressions](patterns/testing.md#startup-memory-regressions); for grouped caches, [Sparse groups and capacity](patterns/collections.md#sparse-groups-and-capacity) |
| Adding, changing or running NUnit fixtures | [Testing](patterns/testing.md) |
| Creating or separating an internal/client application and configuring Framework references | [Independent project setup](patterns/new-projects.md) |
| Architectural layer boundaries | [3-Tier Architecture](3-tier-architecture.md) |

Open the affected [project documentation](../README.md) for the concrete API and
its current consumer path. The topic files describe the practice; project guides
supply the relevant application details.

When adding, changing, renaming or retiring a topic, update this index and its
incoming links. Verify examples against the current implementation and consumers.
