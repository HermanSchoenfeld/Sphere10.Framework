# Sphere10.Framework.Application.Tests

.NET 10 NUnit tests for the UI-independent application foundation in [Sphere10.Framework.Application](../../src/Sphere10.Framework.Application/README.md). The project references only that library. It runs without a browser, ASP.NET Core host or Windows desktop runtime.

The suite protects the `Application.UI` contracts shared by the Blazor and WinForms application frameworks. These include plugins, blocks, menus, parent ownership, metadata snapshots, builders, definition-owned activation metadata, actions, application interactions, host-owned block navigation, actual screen identity and guarded transitions. Further fixtures cover settings providers and user settings, product information and usage services, declarative command lines, named factory registrations, the REST client with its retry policy, and process framework tasks. The suite also covers the application root's initialization, finalization, exit, logger and owned resources separately from process framework tasks. Small neutral classes stand in for the screen contracts and product factories supplied by a UI adapter.

## Run the tests

Install the .NET 10 SDK and run commands **from the repository root**. The test command restores and builds dependencies, then runs NUnit. `BuildRevision=0` supplies an explicit local build revision.

```powershell
dotnet test tests/Sphere10.Framework.Application.Tests/Sphere10.Framework.Application.Tests.csproj -c Release -p:BuildRevision=0
```

Run the metadata and builder fixtures while changing shared definitions:

```powershell
dotnet test tests/Sphere10.Framework.Application.Tests/Sphere10.Framework.Application.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~ApplicationMetadataTests|FullyQualifiedName~ApplicationBuilderTests"
```

The forms fixtures have their own project. Run them while changing the forms library:

```powershell
dotnet test tests/Sphere10.Framework.Forms.Tests/Sphere10.Framework.Forms.Tests.csproj -c Release -p:BuildRevision=0
```

Run the command-line fixtures while changing the command-line layer:

```powershell
dotnet test tests/Sphere10.Framework.Application.Tests/Sphere10.Framework.Application.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~Sphere10.Framework.Application.Tests.CommandLine"
```

Check the dependency boundary separately:

```powershell
dotnet test tests/Sphere10.Framework.Application.Tests/Sphere10.Framework.Application.Tests.csproj -c Release -p:BuildRevision=0 --filter "TestCategory=Architecture"
```

List discovered cases or save NUnit execution results through the standard test runner:

```powershell
dotnet test tests/Sphere10.Framework.Application.Tests/Sphere10.Framework.Application.Tests.csproj -c Release -p:BuildRevision=0 --list-tests
dotnet test tests/Sphere10.Framework.Application.Tests/Sphere10.Framework.Application.Tests.csproj -c Release -p:BuildRevision=0 --logger "trx;LogFileName=application-tests.trx" --results-directory obj/test-results/application
```

Quote combined filter expressions so the shell does not interpret `|`. Use `--no-build` only when the matching configuration has already been built with the current source.

## Contents

`ApplicationDependencyTests` carries the `Architecture` category. `UserSettingsAsyncTests`, `ApplicationProcessLoggingTests` and `ProductUpdateCheckerSchedulerTests` are marked `[NonParallelizable]`. The other fixtures run their cases in parallel.

### Project root

Settings, user-settings, product-usage and running-application fixtures.

| Fixture | Purpose |
| --- | --- |
| [ApplicationAggregateTests](ApplicationAggregateTests.cs) | Shared running-application contract, defensive command membership, notifications and decorator forwarding. |
| [ProductUsageServicesTests](ProductUsageServicesTests.cs) | `ProductUsageServices` encrypted user and system properties persisting without company-specific markers, and first-run dates surviving a provider reopen. |
| [SettingsObjectJsonSerializerTests](SettingsObjectJsonSerializerTests.cs) | Local settings values restoring collections and suppressed values while runtime ownership and the owner's identity stay unchanged. |
| [SettingsProviderAsyncTests](SettingsProviderAsyncTests.cs) | Asynchronous provider dispatch through the decorator, cache restoration after a failed save, eviction on delete and clear, unpublished cancelled saves and getter-only collections. |
| [SettingsProviderDirectionTests](SettingsProviderDirectionTests.cs) | Sync-to-async and async-to-sync provider adapters with caller contexts, failures and cancellation, encrypted saves that keep live edits, auto-save before cache publication and single creation through `Get`. |
| [SettingsProviderPublicationTests](SettingsProviderPublicationTests.cs) | Failed inner saves keeping the previous cache and plaintext draft, a fresh file provider's encrypted round trip and null encrypted fields. |
| [SettingsServicesTests](SettingsServicesTests.cs) | The default settings services raising configuration-change notifications until a handler unsubscribes. |
| [UserSettingsAsyncTests](UserSettingsAsyncTests.cs) | Awaited `GetAsync`, `HasAsync` and `ClearAsync` with auto-save, failures and cancellation, calling-context start, nested provider scopes and independent providers in concurrent flows. |

### Architecture

The dependency boundary check.

| Fixture | Purpose |
| --- | --- |
| [ApplicationDependencyTests](Architecture/ApplicationDependencyTests.cs) | Application assembly dependency closure remaining independent of UI assemblies. |

### CommandLine

The [declarative command lines](../../src/Sphere10.Framework.Application/CommandLine/README.md), read through System.CommandLine without a console.

| Fixture | Purpose |
| --- | --- |
| [CommandLineArgumentsTests](CommandLine/CommandLineArgumentsTests.cs) | Bare and dashed nested commands, lines without commands, defaults and `WasSpecified`, each value policy, global args, enumeration names, groups, `Validate`, exact names, returning the root or a command type, `TryParseExact` and a new instance per parse. |
| [CommandLineMessageTests](CommandLine/CommandLineMessageTests.cs) | Help for the root and nested commands, the version, the message for an empty, mistaken or help line, the error type, `Parse` throwing what `TryParse` reports, overridden steps, mistakes in the class and definition order. |

### Forms

Forms are no longer part of this library. The [forms library](../../src/Sphere10.Framework.Forms/README.md) has its own test project, [`Sphere10.Framework.Forms.Tests`](../Sphere10.Framework.Forms.Tests), which exercises it without a renderer or a network. Its forms under `Fixtures` are copied beside the test assembly. They are the two example forms of the forms README and a form that uses every field and attribute, each in markup and in JSON, and under `Legacy` the forms of an earlier forms product in the older shape, which reading turns into the current one. `validation-cases.json` states a form, the values and the expected messages for each validation case, in a shape a script's own tests can run as well. The JSON Schema is linked in from the Visual Renderer's `Forms` folder. Its fixtures are:

| Fixture | Purpose |
| --- | --- |
| [FormDefinitionSyntaxTests](../Sphere10.Framework.Forms.Tests/FormDefinitionSyntaxTests.cs) | Markup and JSON reading as one model, round trips through both syntaxes, nothing written being lost, `FormMarkup.Read` telling the syntaxes apart, legacy enumeration names, check box conventions and every legacy form loading with all its fields and options. |
| [FormGoldenTests](../Sphere10.Framework.Forms.Tests/FormGoldenTests.cs) | Every fixture written now reading back the same, every field kept, the older `Label` and `HtmlBox` becoming paragraphs that say the same, and both syntaxes having the same meaning. |
| [FormDefinitionValidationTests](../Sphere10.Framework.Forms.Tests/FormDefinitionValidationTests.cs) | Each mistake `FormChecker` names among fields, rules and declarations, the twelve-cell limit, all mistakes reported together and `FileRuleChecker.TryParseSize`. |
| [FormDefinitionInspectionTests](../Sphere10.Framework.Forms.Tests/FormDefinitionInspectionTests.cs) | `FormInspector.Inspect` naming each mistake with its block and its line, warning about what is not read, reporting unreadable markup and JSON where the reader stopped and keeping places true after leading white space, and `GetProblems` naming the block of each problem with `Validate` giving the same messages. |
| [FormDefinitionSchemaTests](../Sphere10.Framework.Forms.Tests/FormDefinitionSchemaTests.cs) | The JSON Schema listing exactly the members, kinds and enumeration names the model writes, with every reference resolving. |
| [FormBinderTests](../Sphere10.Framework.Forms.Tests/FormBinderTests.cs) | The form left unchanged, values and host tokens, option order, host, list and page-loaded sources, one fetch per bind, repeaters with row tokens, nesting and its limit, shared and host validation rules, implied file rules, messages and a host's own texts, section descriptions, display policies per mode, cancellation and every legacy form binding in every mode. |
| [FormValidatorTests](../Sphere10.Framework.Forms.Tests/FormValidatorTests.cs) | Every case of `validation-cases.json`, the cases covering every rule a page knows, custom rule evaluators, a kept file value, a pattern matching as a whole and failing a value when it runs out of time, and the default messages without a binder. |
| [FormProcessorTests](../Sphere10.Framework.Forms.Tests/FormProcessorTests.cs) | An accepted submission with its values, files, summary and context, a rejected one storing nothing, a choice checked against a page-loaded source, upload limits, a posted file key not being taken, the order of storing, hook and event, a derived processor's own check and an unknown form. |
| [FormContentWriterTests](../Sphere10.Framework.Forms.Tests/FormContentWriterTests.cs) | The success message filled with the answers in HTML and in text, an email body written as content with both parts, only the answers and the host's tokens being filled, table cells filled, no message for a form without one, the content left as written, and a block among the fields drawn in its place. |
| [FormStoreTests](../Sphere10.Framework.Forms.Tests/FormStoreTests.cs) | The memory and folder stores of forms and submissions answering one contract, what the folder stores leave on disk, what they refuse and the repository events. |
| [FormServicesTests](../Sphere10.Framework.Forms.Tests/FormServicesTests.cs) | `AddFormServices` registering the services and providers and keeping what the host registered first, no processor unless `AddFormProcessor` asks for it, named sources and rule sets, the `list` provider, and the `url` provider encoding values and reading rows without a network. |

[`FormFixtures`](../Sphere10.Framework.Forms.Tests/FormFixtures.cs) and [`RecordingFormDataSourceProvider`](../Sphere10.Framework.Forms.Tests/RecordingFormDataSourceProvider.cs) are the helpers these fixtures share.

### IoC

[Named service registrations](../../src/Sphere10.Framework.Application/IoC/README.md) by factory.

| Fixture | Purpose |
| --- | --- |
| [NamedFactoryRegistrationTests](IoC/NamedFactoryRegistrationTests.cs) | Singleton and transient factories, a factory receiving its provider, several names of one service type, two collections keeping their own factories under one name and a name refused twice. |

### Lifecycle

Application task runners, process framework tasks and framework builder conventions.

| Fixture | Purpose |
| --- | --- |
| [ApplicationAsyncTaskRunnerTests](Lifecycle/ApplicationAsyncTaskRunnerTests.cs) | Sync-task adapters, awaited priority and parallel phases, aggregate failures, finalizer order and progress after completion. |
| [ApplicationProcessLoggingTests](Lifecycle/ApplicationProcessLoggingTests.cs) | Process initializers using the configured root logger without creating an application, `SystemLog` only as a fallback, and failed process startup disposing its owned provider without running process finalizers. |
| [ApplicationTaskBaseTests](Lifecycle/ApplicationTaskBaseTests.cs) | Explicit dual task contracts, directional bases, worker execution, blocking awaited completion and errors, caller-context safety. |
| [ApplicationTaskRegistrationTests](Lifecycle/ApplicationTaskRegistrationTests.cs) | Keyed application tasks remaining separate from existing unkeyed process tasks and real framework startup/shutdown. |
| [ApplicationTaskRunnerTests](Lifecycle/ApplicationTaskRunnerTests.cs) | Existing initializer phases and finalizer order, task progress/logging, failure propagation and completing every shutdown task. |
| [AutoRunServicesExtensionsTests](Lifecycle/AutoRunServicesExtensionsTests.cs) | `SetAutoRunEnabled` changing a registration only when it differs, and rejecting missing arguments. |
| [FrameworkBuilderConventionTests](Lifecycle/FrameworkBuilderConventionTests.cs) | Module references exposing immediate construction without running their registration. |
| [FrameworkFinalizationTests](Lifecycle/FrameworkFinalizationTests.cs) | Once-only process shutdown tasks before deferred service disposal, failure cleanup, borrowed providers, restart and reentrant shutdown protection. |

### Product

Product information and product services.

| Fixture | Purpose |
| --- | --- |
| [AssemblyProductInformationTests](Product/AssemblyProductInformationTests.cs) | Product attributes read from a supplied assembly or the entry assembly, no borrowing from another assembly when attributes are missing, and null rejection. |
| [ProductServicesProviderTests](Product/ProductServicesProviderTests.cs) | Explicit product information that does not activate operational services, delegation of usage and instance operations, module defaults, version tokens, the last explicit source winning and framework builder product selection. |

### Rest

The [REST client](../../src/Sphere10.Framework.Application/Rest/README.md), answered by a script instead of a network.

| Fixture | Purpose |
| --- | --- |
| [RestClientRetryTests](Rest/RestClientRetryTests.cs) | A rate-limited request repeated whatever its method, a server fault, a network error and a timeout repeated only for a method that is safe to send twice, the limit of repetitions, a client without a policy sending once, content given by the caller sent once, a custom policy and cancellation during a wait. |
| [RestClientTests](Rest/RestClientTests.cs) | Addresses built from the base URL and the query, JSON and `HttpContent` bodies, the `DeleteAsync` that reads a reply, a call header replacing a prepared one, a refused request reported with its status and body, `RequestTimeout` reported as a `TimeoutException`, caller cancellation and release of the HTTP handler. |
| [RestClientTrimmingTests](Rest/RestClientTrimmingTests.cs) | Every method that reads a reply keeping the reply type's constructors and members when the application is trimmed. |
| [RestRetryPolicyTests](Rest/RestRetryPolicyTests.cs) | `RestRetryPolicy` waits doubling up to their cap, a wait the server asks for in seconds or as a point in time accepted up to its limit, a streamed request never repeated and the limit of attempts. |

`ScriptedRestClient` is the `RestClient` these fixtures send through. A script answers its requests in order, and it keeps what was sent.

### UI

The shared `Application.UI` contracts. [UI/TestApplicationModels.cs](UI/TestApplicationModels.cs) holds the internal block, menu and menu-item models that the fixtures share.

| Fixture | Purpose |
| --- | --- |
| [ApplicationActionTests](UI/ApplicationActionTests.cs) | Resolving services from the executing scope, awaited callback completion, cancellation and observable failures. |
| [ApplicationAsyncLifecycleTests](UI/ApplicationAsyncLifecycleTests.cs) | Awaited task and resource completion, paired sync/async dispatch, pending-call coalescing, startup and shutdown cancellation, readiness retry, async disposal, failure cleanup and protected task inventories. |
| [ApplicationBlockAvailabilityTests](UI/ApplicationBlockAvailabilityTests.cs) | Block availability decided once per host from its own provider before copying, startup and permanent-screen exclusion, the empty host, predicate failure, and rejected later registration or admission. The `CheckAvailability` template hands the supplied provider to the protected `DetermineAvailability` hook, rejects a null provider without asking it, and the delegate-taking test block (`ActionTestApplicationBlock` in `UI/TestApplicationModels.cs`) decides with its delegate. |
| [ApplicationBuilderCompositionTests](UI/ApplicationBuilderCompositionTests.cs) | `Add` and `Configure` for items, menus, blocks and plugins, with retained definitions, immediate child builds in declaration order, null rejection, failed children left out and a terminal application. |
| [ApplicationBuilderTests](UI/ApplicationBuilderTests.cs) | Independent products from shared builder factories, exact screen-definition references across caption configuration order, synchronous/asynchronous action replacement, screen/action exclusivity and incomplete-definition rejection. |
| [ApplicationCommandMergeTests](UI/ApplicationCommandMergeTests.cs) | Application-level command protection, contextual block-to-screen replacement, callback identity, owner selection, menu extension, stable ordering, Help placement and separator normalization. |
| [ApplicationCommandProviderContractTests](UI/ApplicationCommandProviderContractTests.cs) | Empty command defaults on applications, blocks, screens and plugins, typed command projection through the shared owner, and decorators forwarding replaced command arrays. |
| [ApplicationDefaultInterfaceDispatchTests](UI/ApplicationDefaultInterfaceDispatchTests.cs) | Typed overrides staying live through both interfaces and the base class, neutral hosts using typed decorator overrides, detached presentation, reusable host class dispatch and mismatched-type rejection. |
| [ApplicationExitDirectionTests](UI/ApplicationExitDirectionTests.cs) | Authoritative sync/async exit primitives and hooks, caller and worker contexts, awaited shutdown and owned cleanup, synchronous confirmation, and pending async-only guard veto, cancellation and forced override. |
| [ApplicationExitFinalizationTests](UI/ApplicationExitFinalizationTests.cs) | Pending cleanup under a synchronous caller context, finalizer self-exit rejection, and retry after overridden finalization rejects work before owned cleanup begins. |
| [ApplicationExitTests](UI/ApplicationExitTests.cs) | Awaited confirmation, all retained screen guards, active block permissions, runtime application context, force escalation, concurrent requests, cancellation, retries, lifecycle cleanup and decorator dispatch. |
| [ApplicationGenericContractTests](UI/ApplicationGenericContractTests.cs) | Explicit typed application host/plugin/block/menu members projecting through the neutral interfaces, typed multiple-host decorator overrides and removable notifications. |
| [ApplicationLifecycleDirectionTests](UI/ApplicationLifecycleDirectionTests.cs) | Abstract neutral lifecycle contracts, sync-first and async-first dispatch, blocking completion and original errors under a caller context, and direction-specific owned disposal. |
| [ApplicationLifecycleTests](UI/ApplicationLifecycleTests.cs) | Application task ownership, initialization and shutdown once, lazy keyed tasks with application injection, provider-disposal fallback, startup failure cleanup, owned resources, logger lifetime and decorator notifications. |
| [ApplicationLoadedPluginLifecycleTests](UI/ApplicationLoadedPluginLifecycleTests.cs) | Cached task inventory from successful loaded plugins, application injection, independent scoped instances, host-owned versus plugin versus process registration, combined priority and finalizer order. |
| [ApplicationMetadataTests](UI/ApplicationMetadataTests.cs) | Abstract block storage through `IApplicationMenu`, defensive membership arrays, independent snapshot graphs with canonical definition references and activators, malformed factories and toolbar commands, reference-based selection, ordering, copied subscriptions and typed-screen validation. |
| [ApplicationParentOwnershipTests](UI/ApplicationParentOwnershipTests.cs) | Required writable ownership contracts, application/block/menu/item parents, persistent startup source, transfer guards, reverse activators, screen lifecycle attachment and removal, disposal and explicit command parent navigation. |
| [ApplicationPluginLifecycleRegistrationTests](UI/ApplicationPluginLifecycleRegistrationTests.cs) | Plugin name required before all task helper overloads, deferred type/factory registrations, built-product name keys, independent transient tasks, factory scope, repeated builds and declaration order. |
| [ApplicationPluginRegistrationDisposalTests](UI/ApplicationPluginRegistrationDisposalTests.cs) | Repeated sync or async disposal that cannot roll back a replacement registration, and retry of a failed rollback without repeating completed cleanup. |
| [ApplicationPluginRegistrationTests](UI/ApplicationPluginRegistrationTests.cs) | Captured registration membership, original plugin/block identities, defensive receipt arrays, receipt validation and startup ordering without rereading mutable plugin blocks. |
| [ApplicationPluginTests](UI/ApplicationPluginTests.cs) | Startup callback/event ordering, plugin ownership validation, defensive arrays, typed block storage through object initializers, independent builders, loaded-plugin provenance and live application blocks. |
| [ApplicationRegistrationBuilderTests](UI/ApplicationRegistrationBuilderTests.cs) | Typed plugins collected in declaration order, configuration deferred to each application, the default title, a terminal and non-reentrant `Build`, and recovery after failed or invalid registrations. |
| [ApplicationScreenContractTests](UI/ApplicationScreenContractTests.cs) | Default help metadata, navigation permission and cancellation-aware lifecycle methods without UI infrastructure. |
| [ApplicationScreenDefinitionTests](UI/ApplicationScreenDefinitionTests.cs) | Plugin/block reference order, exact default references, menu-independent definitions, empty selection, permanent lifetime classification and invalid policy combinations. |
| [ApplicationScreenHostCapabilityTests](UI/ApplicationScreenHostCapabilityTests.cs) | Application-to-host composition, single and multiple host interface boundaries, capability decorators, guarded current-screen closure and safe synchronous versus awaited runtime mode changes. |
| [ApplicationScreenHostNavigationTests](UI/ApplicationScreenHostNavigationTests.cs) | Host-owned block selection and membership, configured defaults, immutable membership arrays, guarded permanent registration/removal and committed notifications. |
| [ApplicationScreenHostTests](UI/ApplicationScreenHostTests.cs) | Resolved actual screen hosting, singleton reuse, async guards and cancellation, atomic batch closure, hidden dirty screens, permanent/empty fallback, snapshots, selection notifications, interface/decorator dispatch and platform view ownership. |
| [ApplicationScreenIdentityTests](UI/ApplicationScreenIdentityTests.cs) | Actual screen reference identity, value-equal instances remaining distinct, rejection of unhosted references, dynamic metadata and an abstract API without IDs, renderer sessions or GUIDs. |
| [ApplicationScreenRegistrationTests](UI/ApplicationScreenRegistrationTests.cs) | Block-local registration resolution, monikers across independent graphs, per-block singleton ownership, menu type shortcuts versus exact monikers, ambiguity rejection, side-effect-free show-screen commands and persistent keys. |
| [ApplicationSettingsTests](UI/ApplicationSettingsTests.cs) | Screen, block and plugin settings discovered from attributes and builders, supplied instances, reset defaults, screen record IDs and keys, save notifications only after provider acceptance, and serialization without runtime ownership. |
| [ApplicationUserInterfaceServicesTests](UI/ApplicationUserInterfaceServicesTests.cs) | Reentrant menu actions through the borrowed host, executing UI-service identity, interaction notifications, host composition, lazy owned fallback services and independent DI-service lifetime. |
| [ScreenActivationPolicyTests](UI/ScreenActivationPolicyTests.cs) | Pure definition validation, compatible aliases, conflicting modes/kinds, platform type validation, atomic host indexing, retained instance lifetime and invalid type/mode rejection. |
| [SharedFluentBuilderTests](UI/SharedFluentBuilderTests.cs) | Typed composition, callback order, unevaluated block availability predicates built into a delegate-taking block, canonical convenience-default inference, explicit overrides, independent owning graphs on repeated builds and wizard reset behavior. |
| [UserInterfaceServicesDispatchTests](UI/UserInterfaceServicesDispatchTests.cs) | Asynchronous interaction and UI dispatch through the shared interface and decorator without platform UI dependencies. |
| [WizardTests](UI/WizardTests.cs) | Navigation and branch updates, owned step arrays, cancellation, retry, concurrent terminal requests, completion-once and decorator forwarding. |

### Updates

Product update contracts, the updater template, the release server's portable updater and the background checker. `ProductUpdateCheckerTests` drives a manual scheduler and controlled service completions, so no case waits for a timer. `ProductUpdateCheckerSchedulerTests` is `[NonParallelizable]` and runs one check on the real scheduler, waiting on the check itself with a deadline.

| Fixture | Purpose |
| --- | --- |
| [ProductUpdateCheckerSchedulerTests](Updates/ProductUpdateCheckerSchedulerTests.cs) | The real scheduler accepting the checker's job, running the first check on a worker and queuing the next run one interval after that check ends. |
| [ProductUpdateCheckerTests](Updates/ProductUpdateCheckerTests.cs) | First check after the initial delay and later checks one interval after the previous ends, one announcement for each version, updates offered again after a refusal, joined concurrent checks, logged failures that keep the schedule, repeated failed announcements, and shutdown that cancels and awaits the check in flight. |
| [ProductUpdateRegistrationTests](Updates/ProductUpdateRegistrationTests.cs) | The module's default service and release-server updater, the host's own service and an updater registered before the module, no checker unless enabled, the checker started and stopped with the process, and one registration with the last options. |
| [ProductUpdateTests](Updates/ProductUpdateTests.cs) | Release-server installer verification by path and through the caller's open stream, accepting a matching file and refusing another hash, a missing or invalid hash, another length and a missing file, plus the check answers (a version is required, an installer is not) and the default service. |
| [ProductUpdaterBaseTests](Updates/ProductUpdaterBaseTests.cs) | The updater template: each operation calls its hook once with the caller's token, a missing answer is no update, a cancelled request never reaches its hook, one installation at a time, a failed installation logged and rethrown and a cancelled one not logged, and progress raised through the hook and the event. |
| [ReleaseServerProductUpdaterTests](Updates/ReleaseServerProductUpdaterTests.cs) | The release server's portable updater answers the service's answer, refuses an offer without its installer's address, passes the token and cannot install by itself. |

The shared `ApplicationBlockBase` stores `IApplicationMenu` directly, so different menu implementations can coexist. Concrete test models derive from the abstract storage foundations in [UI/TestApplicationModels.cs](UI/TestApplicationModels.cs). Test construction does not require unused concrete framework shims. Collection-valued metadata properties return arrays. The tests mutate returned slots and verify that stored membership, parent links and host selection remain intact. Blocks own canonical `ApplicationScreenDefinition` references. Commands, defaults and reverse activators refer to those exact objects within a graph. Snapshot factories clone that graph so independent products cannot reparent each other's commands. Presentation composition borrows references without changing their parents. Names and captions do not identify blocks or screens. Direct test screens and blocks implement the required writable ownership slots rather than relying on empty default implementations.

## Extend coverage without adding a UI dependency

Add a focused case beside the relevant fixture. Derive a small test builder from the shared builder base when testing factory behavior, or implement the shared screen contract directly when testing policies and lifecycle defaults.

For example, a screen with the default lifecycle needs no component or control base class:

```csharp
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Application.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ExampleScreenTests {
	[Test]
	public async Task DefaultScreenAllowsDeactivation() {
		IApplicationScreen screen = new ExampleScreen();
		Assert.That(await screen.CanDeactivateAsync(), Is.True);
	}

	private sealed class ExampleScreen : IApplicationScreen {
		public IApplicationScreenHost Host { get; set; }
		public IApplicationBlock Block { get; set; }
	}
}
```

This illustrates the pattern already covered by `ApplicationScreenContractTests`; add new scenarios for changed behavior rather than duplicating that case. Include the repository license header in new files and follow [the NUnit testing practices](../../docs/guidelines/patterns/testing.md).

Use independent fixture state and controlled task completion for asynchronous behavior. Test invariants such as rejected definitions leaving the host's type index and retained screens unchanged, or a copied graph retaining its own parent and activator membership after the source changes. Keep actual component/control activation, UI dispatch, retained-screen rendering and platform disposal in the adapter test projects.

For plugin lifecycle changes, cover all four helper overloads and verify that an unnamed builder throws immediately without adding a registration. Use the actual built plugin name as the key; identical task types under different plugin names must remain independent. Separate unkeyed process tasks, `typeof(IApplication)` host-owned tasks and successfully loaded plugin tasks. Keep task arrays protected and verify once-only startup/finalization, cleanup after failures, and direction-specific dispatch through `Sync...Base` or `Async...Base`. Exit coverage must include refusal, retained screen and block guards, forced override, and cleanup completion before platform closure.

## Dependency and adapter validation

`ApplicationDependencyTests` traverses referenced Sphere10 assemblies from the Application assembly and rejects UI assembly families, including ASP.NET Core, JS interop, WinForms, WPF, MAUI and platform-specific framework projects. An `Architecture` failure should be investigated as a dependency boundary change; adding a UI reference to this test project is not a substitute for an adapter test.

The separate [NuGet consumer validation](../../scripts/package-consumers/README.md) checks the resolved package and framework references of an external Application-only consumer. It complements assembly-reference tests by examining the packaged dependency graph.

When shared contracts change, also run the [Blazor adapter suite](../Sphere10.Framework.Web.AspNetCore.Blazor.Tests/README.md):

```powershell
dotnet test tests/Sphere10.Framework.Web.AspNetCore.Blazor.Tests/Sphere10.Framework.Web.AspNetCore.Blazor.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~SharedPresentationAdapterTests|FullyQualifiedName~ApplicationBlockTests"
```

On Windows, run the native adapter fixture as well:

```powershell
dotnet test tests/Sphere10.Framework.Windows.Forms.Tests/Sphere10.Framework.Windows.Forms.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~ApplicationPresentationAdapterTests"
```

See [the Application library guide](../../src/Sphere10.Framework.Application/README.md), [the Blazor guide](../../src/Sphere10.Framework.Web.AspNetCore.Blazor/README.md) and [the WinForms guide](../../src/Sphere10.Framework.Windows.Forms/README.md) for their respective integration patterns. Both solutions and CI include this shared suite.

If a filter matches no tests, inspect `--list-tests`; fixture namespaces do not necessarily mirror the `UI` folder. SDK and restore failures happen before NUnit execution, so check `dotnet --info` and the first reported build error before investigating a fixture.
