# Application Patterns

Demonstrates complete application interactions (card catalogues, keyed editors, native commands, guided wizards and theme presets) composed from the public Sphere10 Blazor APIs.

This block demonstrates complete, generic application interactions composed from the public Sphere10 Blazor APIs. It sits beside the component reference, and the original grid, tables, dialogs, wallet wizard and legacy examples remain available. All sample data belongs to the current service scope and resets on browser refresh.

`ShowcasePlugin.Configure` registers the block, its menus, its six screens and the scoped `CollectionCatalogue`. The screens derive from `ApplicationScreen`, and the wizard steps derive from `BlazorWizardStep<WorkspaceSetupDraft>` or, for the records screen, `BlazorWizardStep<NewProductDraft>`. Razor components compile to public partial classes named after their files. The block is hosted by the tester's [Application](../Application/README.md) workspace, and `WizardsPage` in [Pages](../Pages/README.md) reuses `GuidedWorkspaceDemo`.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`ShowcasePlugin`](ShowcasePlugin.cs) | static class | Configures the Application patterns plugin: its block, menus, screen definitions, scoped services and lifecycle tasks |

### Cards

| Type | Kind | Purpose |
|---|---|---|
| [`CardsScreen`](Cards/CardsScreen.razor) | class | Razor screen that shows the catalogue as filterable, paged artwork cards or a native `BlazorGrid` and opens keyed detail editors |
| [`CollectionArtwork`](Cards/CollectionArtwork.razor) | class | Razor deterministic, theme-aware SVG cover chosen by a variant number and label |
| [`CollectionCatalogue`](Cards/CollectionCatalogue.cs) | class | Scoped, synchronized sample catalogue that returns detached copies, saves edits and raises `Changed` |
| [`CollectionDataSource`](Cards/CollectionDataSource.cs) | class | Read-only, notifying `ListDataSource` over one fetched catalogue capture, with text, status and category filters |
| [`CollectionDetailScreen`](Cards/CollectionDetailScreen.razor) | class | Razor keyed editor for one collection with a draft, Save and Discard commands and an unsaved-changes guard |
| [`CollectionStatus`](Cards/CreativeCollection.cs) | enum | Sample collection status: `Draft`, `Active` or `Archived` |
| [`CreativeCollection`](Cards/CreativeCollection.cs) | class | Circuit-local sample collection entity with copy and edit comparison |

### Commands

| Type | Kind | Purpose |
|---|---|---|
| [`CommandsScreen`](Commands/CommandsScreen.razor) | class | Razor screen that contributes File, Tools, nested Export and toolbar commands whose enabled and visible states follow the selected document. Its toolbar groups commands with separators and shows two captions, and its Tools menu holds a long entry, for the application's menu-width and separator options |

### Records

| Type | Kind | Purpose |
|---|---|---|
| [`EditionRecord`](Records/EditionRecord.cs) | record | Sample product edition with name, code, price and maximum seats |
| [`NewProductDraft`](Records/NewProductDraft.cs) | class | Values entered in the New Product wizard and shown on its review step |
| [`NewProductReviewStep`](Records/NewProductReviewStep.razor) | class | Razor review step whose "Review Product" group box shows the entered values as `Label: Value` lines and finishes with Create |
| [`NewProductStep`](Records/NewProductStep.razor) | class | Razor wizard step whose "Product" group box enters a product's name, code, version and status (Active or Retired radios) as `FieldGrid` rows |
| [`ProductRecord`](Records/ProductRecord.cs) | class | Circuit-local sample product with its editions |
| [`ProductRecordSource`](Records/ProductRecordSource.cs) | class | `ListDataSource` over twelve sample products that sorts before paging and adds and removes rows for the screen's commands |
| [`ProductStatus`](Records/ProductRecord.cs) | enum | Sample product status: `Active` or `Retired` |
| [`RecordsScreen`](Records/RecordsScreen.razor) | class | Razor power-user screen: File and Product menu commands and icon toolbar items enabled from the selection, a compact grid with icon row commands, a header reload icon and bound selection, and a detail panel of `FieldGrid` values and an editions grid in a `SplitContainer` |

### Themes

| Type | Kind | Purpose |
|---|---|---|
| [`ThemeStudioScreen`](Themes/ThemeStudioScreen.razor) | class | Razor screen that filters `ThemeCatalog` presets and applies the chosen one to a release-board layout, chart, form and dialog |

### Wizards

| Type | Kind | Purpose |
|---|---|---|
| [`GuidedWizardsScreen`](Wizards/GuidedWizardsScreen.razor) | class | Razor screen that hosts `GuidedWorkspaceDemo` |
| [`GuidedWorkspaceDemo`](Wizards/GuidedWorkspaceDemo.razor) | class | Razor launcher that runs the workspace setup wizard embedded in a `BlazorWizardHost` or in a dialog and shows the last completed summary |
| [`WorkspaceAccessStep`](Wizards/WorkspaceAccessStep.razor) | class | Razor wizard step whose "Workspace Access" group box chooses Invitation Only or Anyone In The Organization by radio |
| [`WorkspaceCapacityStep`](Wizards/WorkspaceCapacityStep.razor) | class | Razor wizard step whose "Workspace Capacity" group box validates a capacity of 1 to 100 people |
| [`WorkspaceDigestStep`](Wizards/WorkspaceDigestStep.razor) | class | Razor wizard step whose "Weekly Digest" group box sets the digest option, the last step before the review, so the review asks for a fresh acknowledgement |
| [`WorkspaceModeStep`](Wizards/WorkspaceModeStep.razor) | class | Razor wizard step whose "Workspace Mode" group box chooses Solo or Team, each in bold with its explanation, and composes the remaining route |
| [`WorkspaceNameStep`](Wizards/WorkspaceNameStep.razor) | class | Razor wizard step whose "Workspace Name" group box requires the workspace name |
| [`WorkspacePresetStep`](Wizards/WorkspacePresetStep.razor) | class | Razor detour step whose "Choose Preset" group box chooses a preset by radio, applies it with Apply Preset and returns to the Starting Preset step |
| [`WorkspaceReviewersStep`](Wizards/WorkspaceReviewersStep.razor) | class | Razor wizard step whose "Team Reviewers" group box, injected after the mode only for team workspaces, requires at least one reviewer |
| [`WorkspaceReviewStep`](Wizards/WorkspaceReviewStep.razor) | class | Razor review step whose "Review Workspace" group box shows every choice as a `Label: Value` line and requires acknowledgement |
| [`WorkspaceSetupDraft`](Wizards/WorkspaceSetupDraft.cs) | class | Draft model owned by one wizard run, with name, mode, capacity, access, digest, reviewers, preset and acknowledgement |
| [`WorkspaceSetupFlow`](Wizards/WorkspaceSetupFlow.cs) | static class | Replaces the steps after the mode with the team reviewers, if chosen, then starting preset, capacity, access, digest and review; opens and returns from the preset chooser and supplies step titles |
| [`WorkspaceStartingPresetStep`](Wizards/WorkspaceStartingPresetStep.razor) | class | Razor wizard step whose "Starting Preset" group box shows the preset and opens the preset chooser detour with Choose Preset |

## Suggested tour

1. **Cards & collections:** filter or search the nine creative collections, select a cover, switch to the native table, then open two different collections. Reopening one returns to its existing tab. Edit its name, try to leave with an unsaved draft, then use Save collection or Discard changes. Saving refreshes the shared catalogue.
2. **Menus & commands:** choose a sample document and inspect the active File, Tools and toolbar commands. Export contains nested Documents and Structured data groups. Clear the document selection, disable review actions or reveal diagnostics to see enabled and hidden command states change. Prepared exports remain a readable local preview. The tester turns on `WithAutoSizedMenus()` and `WithTrimmedToolBarSeparators()`: open Tools to see the menu grow to its longest entry, and narrow the window to see the toolbar wrap without a separator at the start or end of a row.
3. **Power-user records:** the body shows only data. Select a product to fill the detail panel and enable Open, Retire and Delete in the toolbar and the Product menu; hover an icon for its name. New Product (the toolbar command that shows its text) opens a wizard of a Product step and a Review Product step, Retire and Delete ask for confirmation, and File holds the screen's New and Delete beside the application's commands. Use the row icons or double-click to open, the header icon to reload, and drag or arrow-key the splitter; its position is remembered.
4. **Guided workflows:** start Workspace setup inline or in a dialog. Each step asks one thing in one group box: name, mode, team reviewers, starting preset, capacity, access, weekly digest and review. Required fields validate on Next. Choose Team to add Team Reviewers, go Back to change to Solo, and take the preset chooser detour from Starting Preset. Applying or backing out of a preset returns to Starting Preset. Review the values before creating a workspace; cancelling retains the last completed summary.
5. **Theme studio:** browse every ThemeCatalog preset, filter by name or light/dark scheme, and inspect a complete release-board layout. Edit the note, select a chart bar by pointer or keyboard, then change the preset. The same components and draft remain in place. Open a preview dialog and compare the exhaustive color/component gallery through its link.

The Overview also has an **Activate the block's default screen** checkbox. It switches the native ApplicationShell behavior between browsing a block's menus and activating its default screen. Ordinary screen guards apply in both modes.

## Source and public APIs

| Example | Source | Library foundations |
| --- | --- | --- |
| Plugin and block composition | [ShowcasePlugin.cs](ShowcasePlugin.cs) | AddPlugin, AddBlock, AddMenu, canonical screen definitions, scoped services and named initializer/finalizer registration |
| Card/table catalogue | [CardsScreen.razor](Cards/CardsScreen.razor), [CollectionDataSource.cs](Cards/CollectionDataSource.cs) | BulkFetchDataSource, BlazorGridController, BlazorGrid, PageSizeSelector, ExpandsToFit |
| Keyed editor | [CollectionDetailScreen.razor](Cards/CollectionDetailScreen.razor) | ApplicationScreenActivation parameters and instance key; HasUnsavedChanges, CanDeactivateAsync, NotifyScreenChanged |
| Native commands | [CommandsScreen.razor](Commands/CommandsScreen.razor) | Menus/ToolBarItems, merge by ID, WithChildren, EnabledWhen, WithVisibility and ViewService |
| Power-user records | [RecordsScreen.razor](Records/RecordsScreen.razor), [NewProductStep.razor](Records/NewProductStep.razor), [NewProductReviewStep.razor](Records/NewProductReviewStep.razor) | Application.FileMenuId, icon-only toolbar and WithToolBarText, render-published command state, BlazorGrid Density, ActionStyle, RowCommands, ReloadPlacement, Footer, SelectedItem and ItemOpened, SplitContainer and FieldGrid |
| Guided wizard | [GuidedWorkspaceDemo.razor](Wizards/GuidedWorkspaceDemo.razor), [WorkspaceSetupFlow.cs](Wizards/WorkspaceSetupFlow.cs) | BlazorWizardBuilder, conditional UpdateSteps, BlazorWizardStep, embedded BlazorWizardHost and ViewService.WizardDialogAsync |
| Theme studio | [ThemeStudioScreen.razor](Themes/ThemeStudioScreen.razor) | ThemeCatalog, scoped IThemeService, ThemeProvider, semantic CSS tokens and themed dialogs |

The cards are an application-specific view over the existing data-source/controller APIs; no parallel card data framework is introduced. SVG artwork is deterministic and theme-aware. Collection IDs are passed into retained screens rather than copying mutable catalogue entities into registration metadata. Catalogue read and write scopes return detached copies.

`CardsScreen` opens the collection editor with its own `Host.OpenScreenAsync(Block, definition, activation)`, using the canonical definition from `Block.ScreenDefinitions`. Its entity ID and reuse key identify application data and retained sessions; command execution does not look up block/menu IDs. Menus and command items retain their `Parent` ownership, screens expose `Host` and `Block`, and `Block.Parent` gives access to the running application and its logger.

Showcase declares `WithName("Application patterns")` before registering its startup and shutdown tasks. It is one of the [four lifecycle-enabled demo plugins](../README.md#plugin-initialization-and-shutdown). Initializing/finalizing the circuit's application executes those tasks once, while `LoadedPlugins` retains the shared startup plugin definition and `Application.Blocks` exposes the live runtime block.

Command definitions are shared between the native menu and toolbar. Availability is checked by the host as well as presented by its renderers. Screen-specific Tools and File contributions follow the active screen, and the common application menus remain available.

Both wizard hosts run the same steps and completion configuration. Their draft is separate from the copied completion snapshot. The existing wallet and legacy widget wizards continue to demonstrate their own cancellation policies and earlier component generation.

## Verification

Use the commands in the [tester guide](../README.md#verify-changes) and [Blazor test guide](../../../tests/Sphere10.Framework.Web.AspNetCore.Blazor.Tests/README.md). `ShowcaseBrowserTests` checks the actual menus, keyboard navigation, card/grid state, retained editors, conditional wizard flows, theme state and mobile containment. `CollectionShowcaseTests` and `GuidedWorkspaceWizardTests` cover detached data, filtering/paging/invalidation and wizard mutation/validation. Existing shell, grid, theme and wizard browser fixtures remain part of the regression walkthrough.
