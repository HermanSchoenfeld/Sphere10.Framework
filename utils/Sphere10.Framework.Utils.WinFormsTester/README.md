# WinForms Tester

Build and run `Sphere10.Framework.Utils.WinFormsTester.csproj` on Windows. The application starts with `BlockMainForm.ScreenMode = ScreenMode.MultiView` configured through `UseMainForm`. It uses `HighDpiMode.DpiUnaware` so Windows bitmap-scales the complete interface, preserving the legacy screen and dialog layouts. Shared build settings keep `ForceDesignerDPIUnaware=true` for the Visual Studio designer. `UseMainFormSettings()` enables per-user window placement: resize or move the main window, close it through an accepted exit, then restart to restore its size, monitor, maximized state, and left menu width. Settings are written once by the framework shutdown task after accepted exit. The menu starts at 320 logical pixels and can expand to 480, with a smaller limit when the content needs room. Drag the divider to test your own width, including closing with the menu collapsed; moving or resizing does not write settings.

`Program.cs` loads two application plugins through `AddWinFormsApplicationPlugin`. **Workspace demonstrations**, configured by `WinFormsDemoPlugin.Configure`, contributes Workspace and Notes. **Component demonstrations**, configured by `WinFormsComponentDemoPlugin.Configure`, contributes Controls, Styling, Data And Collections, Integration, Protocols, and Utilities. Both appear in `IApplication.LoadedPlugins`; each block's `Source` identifies its contributing plugin. The application's live `Blocks` array supplies eight independent bottom-left navigation buttons in the same order. Startup selects Settings from the Workspace block.

<!-- domains:begin -->
## Domains

Every folder of `Sphere10.Framework.Utils.WinFormsTester` is a domain with its own README, which lists all of its public types.

| Domain | What it provides | Source |
|---|---|---|
| [Lifecycle](Lifecycle/README.md) | Plugin initializers and finalizers that log startup and shutdown progress, and the lifetime that completes demonstration output before shutdown. | [source](Lifecycle/) |
| [Resources](Resources/README.md) | Images and sounds embedded through `Properties/Resources.resx` for the tester's block buttons, menus, toolbars and sound demonstrations. | [source](Resources/) |
| [Screens](Screens/README.md) | The tester's demonstration screens, with the sample entities, data sources, helper controls and streams they use. | [source](Screens/) |
| [Wizard](Wizard/README.md) | The pages and model of the demonstration wizard opened from **Workspace > Wizard > Demo Wizard**. | [source](Wizard/) |

### Project root

Types declared in the project folder itself:

| Type | Kind | Purpose |
|---|---|---|
| [`ModuleConfiguration`](ModuleConfiguration.cs) | class | Module configuration that registers the usage-count initializer and installs the application's Views menu through `WinFormsDemoPlugin.ConfigureApplicationCommands` during initialization. |
| [`WinFormsComponentDemoPlugin`](WinFormsComponentDemoPlugin.cs) | static class | Configures the Component demonstrations plugin with its Controls, Styling, Data And Collections, Integration, Protocols and Utilities blocks, lifecycle tasks and output lifetime. |
| [`WinFormsDemoPlugin`](WinFormsDemoPlugin.cs) | static class | Configures the Workspace demonstrations plugin with its Workspace and optional Notes blocks, the demo wizard and the screen-mode commands. |
<!-- domains:end -->

## Plugin lifecycle and splash

Each plugin calls `WithName(...)` before registering two initializers and two finalizers from the [Lifecycle folder](Lifecycle) through `AddInitializer<T>()` and `AddFinalizer<T>()`. Calling either helper, including its factory overload, before declaring a name throws `InvalidOperationException` immediately. Registrations use the built plugin's name as their service key; duplicate plugin names are rejected during loading.

| Plugin | Initializers | Finalizers |
|---|---|---|
| Workspace demonstrations | `DemoPluginInitializer`, `DemoWorkspaceInitializer` | `DemoPluginFinalizer`, `DemoWorkspaceFinalizer` |
| Component demonstrations | `DemoComponentInitializer`, `DemoIntegrationInitializer` | `DemoComponentFinalizer`, `DemoIntegrationFinalizer` |

The eight tasks derive from `AsyncApplicationInitializerBase` or `AsyncApplicationFinalizerBase` and override only the async operation; the directional bases provide their synchronous counterparts. Each logs its plugin and phase through `IApplication.Logger` around a cancellable `Task.Delay`. Startup therefore demonstrates four plugin initialization steps alongside the original process tasks; shutdown demonstrates four plugin finalization steps alongside the original process finalizers. The application's initializer and finalizer collections remain protected implementation details.

The application resolves and caches these tasks from its own service provider for successful `LoadedPlugins`. The combined inventory starts with host-owned application registrations, then plugins in `LoadedPlugins` order and each plugin's tasks in declaration order. Initializer priorities apply within the sequential and parallelizable phases; finalizers execute in combined inventory order. Building a plugin or resolving the application does not execute its tasks.

The runner starts the framework, installs the blocks, and awaits `application.InitializeAsync()` under the startup splash before showing the main form. `ModuleConfiguration.cs` retains its original unkeyed usage initializer, and the original process startup tasks and splash fades remain in their existing phases.

**File > Exit** and closing the main window defer to `application.ExitAsync()`. After confirmation and screen/block permissions succeed, the shutdown splash appears while the main window remains open with interaction disabled. It displays application finalization and framework shutdown tasks; the main window closes as the last step after those tasks, followed by service disposal and splash cleanup. Declining confirmation or a permission guard leaves the application running. Forced exit skips those decisions but still completes shutdown tasks. The application coordinates repeated requests and runs plugin tasks once.

Startup registration also rejects recursive attempts to load the same plugin name. If registration fails, newly added lifecycle task descriptors under that name are discarded so a later successful plugin cannot inherit abandoned tasks; ordinary `AddServices` side effects retain their existing behavior.

Run from the repository root. The tester targets `net8.0-windows`, `net9.0-windows` and `net10.0-windows`, and also `net11.0-windows` with a .NET 11 SDK, so `dotnet run` needs `-f` to pick one. `-f net10.0-windows` works with either SDK:

```powershell
dotnet run --project utils/Sphere10.Framework.Utils.WinFormsTester -c Release -f net10.0-windows -p:BuildRevision=0
```

## Product updates and the Windows Store distribution

`Program.cs` calls `UseProductUpdates()`, so the tester checks for updates 30 seconds after start and then hourly, and would show the "New Version Available" notice. The tester has no release server, so the Application module's `NoOpProductUpdateService` never finds an update.

The project demonstrates how a product selects its update channel at build time. An ordinary build uses the release server's `WindowsReleaseServerProductUpdater`. A Windows Store build, `dotnet build utils/Sphere10.Framework.Utils.WinFormsTester -c Release -p:BuildRevision=0 -p:Distribution=WindowsStore`, targets the Windows SDK frameworks (`$(FrameworkWindowsStoreTargetFrameworks)`), references `Sphere10.Framework.Windows.Store` and defines `WINDOWS_STORE`, under which `Program.cs` adds the [Windows Store library's](../../src/Sphere10.Framework.Windows.Store/README.md) module and so uses `WindowsStoreProductUpdater`. An unpackaged run of that build has no package identity, so its checks answer no update.

## Demo organization

| Block | Demonstrations |
|---|---|
| Workspace | Screen Hosting, single/multi-view switching, navigation samples, and wizard. The empty workspace is a hidden screen definition in this block. |
| Notes | Permanent Notes and guarded removal of the Notes block. |
| Controls | The complete searchable control catalog, input controls, the hex editor, layout, and visual feedback. |
| Styling | Block Selector Styles, which switches this window's block selector shape and colour style live, and the Explorer Bar Designer, which edits a complete explorer bar theme and applies it to the navigation sidebar. |
| Data And Collections | Visual Grid, the separate raw SourceGrid engine gallery, ObjectSpace, transactional/observable collections, Merkle trees, and Bloom filters. |
| Integration | Email, WebSockets, database connection controls, Windows input/hooks, sounds, and application services. |
| Protocols | Kademlia DHT, which runs a network of loopback nodes of [Sphere10.Framework.Communications.Protocols](../../src/Sphere10.Framework.Communications.Protocols/README.md) and stores and looks up pairs from any node. |
| Utilities | Compression, cryptography, text/image/file transformations, logging output, user settings, scheduling, and visual inheritance. |

Choose a block from the bottom navigation buttons, then open a screen from its menus. Block selection changes the available navigation without changing the active screen. The former generic Block 1/Block 2 and repeated Opt entries are replaced by these functional groups; the original Screen A/B/C examples are under **Workspace > Navigation Samples** as **Calendar And Toolbar**, **Expandable Panels**, and **Task Pane Grids**.

**Controls > Input > All controls by class name** opens the complete native control catalog. Search a class name, namespace or category, select its exact fully qualified class label, and interact with the real example. **Show live properties** opens the selected instance's property inspector; complete workbenches start with more preview space. Complex chart, SourceGrid, appointment, database and CRUD controls use populated workbenches and select the chosen control's tab automatically. Forms, popups and wizard steps open through owned native windows. Abstract bases explicitly identify the concrete example, and generic wizard types use a closed `LogOutputConfiguration` model. Examples are constructed only when selected and disposed when replaced or closed. `ControlCatalogTests` compares the catalog against exported `Control` and `ToolStripItem` types from all referenced native UI and database-provider assemblies, so an added public native widget cannot silently remain absent.

The shared `IApplicationScreenHost` owns block registration, navigation and screen lifecycle. It exposes actual native controls by reference. The form's `IUserInterfaceServices` provides interactions and object-based menu execution through `ExecuteMenuItemAsync(item)`. Each item reaches its declaring block through `item.Parent.Parent`; each registered block reaches the application through `Parent` and its contributor through `Source`. Screen examples use their own `Host` and `Block` to navigate or close themselves, including when detached, and can log through `Block.Parent.Logger`. Typed hosting uses the generic base contract; native tab and docking commands remain on `IApplicationScreenHost`. `SharedScreenHostIntegrationTests` verifies service identity, shared reference operations and native presentation behavior.

Blocks own their `ScreenDefinitions` independently of navigation. Each screen menu item references its canonical registration held by the block; the default is a `DefaultScreenDefinition` reference, and the definition's `Activators` array records its attached menu commands. Definitions carry lifetime and screen-kind policies directly. Native menu/toolbars use the reusable merge controls: compatible headings combine by displayed caption while explicit `MergeAction` / `MergeIndex` retain their meaning. Screen registrations have block-local identity and can declare stable persistence keys; navigation captions do not define that identity. The shared metadata classes are abstract `ApplicationBlockBase`, `ApplicationMenuBase<TItem>`, and `ApplicationMenuItemBase`; native `ApplicationMenuItemBase` and `WinFormsLinkMenuItemBase` remain abstract intermediates. Concrete screen and action items add images, placement, and resource ownership.

## Default, permanent, and empty screens

The normal profile selects **Settings** as the first declared default and also opens **Permanent Notes**. Select the permanent tab, type notes, and try normal screen switching: selection may change, but its instance remains. It has no close glyph; middle-click, context-menu close, undocking, and **File > Close screen** cannot remove it. Switch to SingleView and back to MultiView to verify that its notes and instance number survive.

Select the **Notes** block and choose **Remove Notes Block**. This uses the framework's guarded block removal. Its cancellation checkbox can prevent removal; clear it and retry. Then select **Workspace > Screen Hosting > Close Ordinary Screens**. The cached empty screen appears without a tab and reports `Kind: Empty`. Edit its notes, open Settings, and close the ordinary screens again: the same empty instance and notes return. A permanent or detached ordinary screen prevents the placeholder from appearing.

The alternative profile starts directly on a multi-instance empty screen and omits the Notes block:

```powershell
dotnet run --project utils/Sphere10.Framework.Utils.WinFormsTester -c Release -f net10.0-windows -p:BuildRevision=0 -- --empty-multi
```

Open Settings, then choose **Workspace > Screen Hosting > Close Ordinary Screens**. The returned placeholder has a new instance number and fresh notes because the previous instance was disposed on navigation. Both profiles use the same host and shared policies; `WinFormsDemoPlugin.Configure` sets the Workspace default, hidden placeholder lifetime, and optional Notes block together.

## Expandable grid panels and recursive hierarchy

Open **Data And Collections > Visual Grid > Expandable Panels And Hierarchy**.
Use the + gutter or select a row and press Right/Left. The recursive-table row
opens a child `VisualGrid`, whose children can open more grids below their own
rows. Child tables hide title/search, column headings and footer independently;
they explicitly use Single Paged and retain native vertical scrolling.

The other rows show a designer-authored image-and-description panel and an
ordinary editable TextBox panel through the same `VisualGridControlDetail` API.
Type into the panel, enable **Simulate Slow Detail Preparation**, then **Publish
New Snapshot**. Native rows and editors stay usable while detached values are
prepared. Surviving panels, selection and widths remain; collapse disposes the
owned panel and recursive descendants. The top checkboxes independently toggle
the root title/search, column headings and footer. No OS inventory is queried.

## Screen Hosting walkthrough

Ordinary screens use the framework's **MultiInstance** default: every menu activation opens an independent instance, including each **Workspace > Navigation Samples** item. **Settings** explicitly uses SingleInstance so repeated clicks reuse its tab. The permanent and empty-screen test profiles keep their declared policies.

1. In **Workspace > Screen Hosting**, click **Settings** repeatedly. The Settings registration is single-instance; the same tab and instance number remain selected.
2. Click **New Design** twice. The Design registration is multi-instance; each tab has its own instance number, editable notes, counter, and event log.
3. Type different notes in each tab. Switch between tabs and use **Settings N** / **Design N > Actions**, or its counter toolbar button. Both must operate on the selected instance, and only its menu and toolbar should be merged into the main window. Browse another block while keeping the screen visible: `SelectedBlock` changes navigation, while `ActiveBlock` and its commands still follow that visible screen. Detach another screen and check that its window composes its own active owner commands independently.
4. Right-click a tab and choose **Undock**, or drag a selected tab away from the tab headers and release. Try the rightmost tab and the last remaining tab as well. Its notes and counter remain intact. The compact detached window shows its own **File** and **Actions** menus directly, and retains the screen's original toolbar. Check its caption icons for **Re-dock**, **Minimize**, **Maximize/Restore**, and **Close**. Minimize and restore through the taskbar, double-click the title to maximize/restore, and resize using the window edges. The main window continues to show the selected docked screen's controls, or an empty content panel when all screens are detached.
5. Undock Settings and click **Settings** in the main window's navigation again. This should focus the existing detached window without creating another tab.
6. Move the detached window's title bar close to the main tab strip. A highlighted tab-sized **Release to dock** preview and text hint show the insertion point and screen title, using the navigation pane's blue. The tabs should stay stationary without flickering while the pointer remains at that position. Moving the screen body over the workspace should not offer docking. Release to dock, or move away to dismiss the preview. The caption's **Re-dock** icon or **Ctrl+Shift+D** also returns it directly.
7. Reorder tabs by dragging along the tab bar. Tabs move while the mouse is held down; Escape restores the original position. Close tabs with their close button, middle-click, or context menu. Closing a detached window also closes that instance.
8. Select **Use SingleView** to close other ordinary open views and hide the tab bar. Permanent screens remain retained. **Use MultiView** shows the selected screen as a tab again. SingleView caches single-instance screens when navigating away and disposes multi-instance screens.
9. Check **Block switching away…** in a workspace. Attempts to leave, close, undock, redock, or remove that screen through a mode change should be cancelled. Clear the checkbox to continue. Watch the event log; the instance number and notes should survive cancelled operations.
10. Use the **sidebar icon** at the start of the main toolbar, or **Ctrl+Alt+M**, to collapse and restore the entire blue navigation menu. Its tooltip changes between **Hide sidebar** and **Show sidebar**. Its width and collapsed preference survive screen changes; no extra panel or gutter should surround the content when collapsed.
11. With cancellation unchecked, choose **File > Exit** or close the main window, then choose **Yes**. Watch the shutdown splash show both plugins' finalization messages while the main window remains behind it. The main window and detached windows close after shutdown work finishes. Choosing **No** keeps the application open. The confirmation uses native WinForms async modality.
12. Use **Rename tab...** in a screen's toolbar or **File** menu to try short, medium, and long titles. Tabs should grow to fit up to their maximum width, then show an ellipsis. Hover to read the full title. When detached, verify **File > Close screen** closes that screen and honors its cancellation checkbox.
13. Move the application and detached screens between monitors at different scaling settings (for example 100%, 150%, and 200%). Windows should bitmap-scale the complete windows. Check that navigation labels and dialog buttons remain visible and that tab titles, close buttons, docking previews, and menu collapse/restore retain their layout.
14. Open **Plain Screen (no bars)** and detach it. Its content should start directly below the caption, with no empty menu, toolbar, or tab row. Edit the notes, re-dock, and detach again to check that the same content survives. Also check a regular Settings or Design screen: only their actual menus and toolbar should occupy space.

The remaining demonstrations are grouped by function as listed above and can be opened side by side. **Integration > Connections > WebSockets** polls reports on a UI-owned timer that stops when its handle is destroyed and resumes when recreated. Switching, detaching, re-docking, and closing that screen must not leave a callback invoking a missing handle. The **Integration > Windows Integration > Input Hooks** screen batches worker events for a UI timer, stops its hooks while its handle is unavailable, and releases hook subscriptions and resources on close or direct disposal. Reopening or re-docking it must not leave callbacks updating a disposed screen.

Open **Controls > Layout > Miscellaneous Controls**, then select **Framework
utility experiments > Compression comparison**. The action compares four sample
sizes and verifies compression, compression with
encryption, and encryption round trips. Its button becomes **Cancel comparison**
while running. Cancellation or actual screen destruction stops further codec
calls; closing the screen or application does not wait on the worker. Hiding a
retained screen does not cancel its operation. Results and cancellation feedback
are written on the screen's owning UI thread.

## Independent screen registrations

`WinFormsDemoPlugin` registers screens through block `AddScreen` callbacks before
adding menus. Menus use `AddShowScreenItem` or a presentation-only `AddItem` that
references one of those registrations. Defaults resolve an existing registration.
A type-based menu reference selects the first matching registration in its block;
the CPU/GPU commands use exact `out` registration references.

The **Workspace > Screen Hosting** menu puts the alternatives together:

| Menu item | Builder example | Target |
|---|---|---|
| **First Design (by type)** | `AddShowScreenItem<ScreenHostingDesignTestScreen>(...)` | The first matching registration, **Design**. |
| **First Design (by runtime type)** | `AddShowScreenItem(typeof(ScreenHostingDesignTestScreen), ...)` | The same first **Design** registration. |
| **CPU Inspector** / **GPU Inspector** | `AddShowScreenItem(cpuInspector)` / `AddShowScreenItem(gpuInspector)` | The exact moniker captured by `AddScreen(..., out registration)`. |

Try each type shortcut twice: every click opens a new Design instance because
that registration is multi-instance. Then alternate the CPU/GPU commands: each
reuses its own single-instance inspector even though all three registrations use
the same screen class. The original **New Design** command remains available.

Open **Workspace > Screen Hosting > CPU Inspector** and **GPU Inspector**. Both use
`ScreenHostingDesignTestScreen`, with independent stable keys, titles and
registration activators. Each command reuses its own single-instance tab; it
does not reuse the other inspector. **New Design** uses a separate multi-instance
registration of the same type, so its drafts and lifetime stay independent.

Choose **Open Menu-free Inspector**. This action opens an exact block registration
that has no screen-navigation item. It still appears as an ordinary hosted screen
and follows the same leave, close and disposal guards. Its registration does not
gain a synthetic command. These examples configure the controls without opening
them during registration.

## Chart showcases

All three chart screens initialize their examples through `OnLoad`, rather than
seeding captures in constructors. The live dashboards resume through display and
visibility overrides, pause while hidden, and stop their timers in
`OnDestroyScreen` with an idempotent disposal fallback. Docking preserves their
existing samples. They own no application-wide sampler; see
[application and screen lifetimes](../../docs/guidelines/patterns/application-ownership.md#application-and-screen-lifetimes).

Open **Controls > Charts** for three complementary screens. Every dataset is
simulated; these examples do not read the computer's hardware, network or business
records. The gallery demonstrates the native chart engine, while the two
dashboards demonstrate reusable Framework controls over application-owned data.

| Screen | What to explore |
| --- | --- |
| **Data Visualization Gallery** | 39 examples: every one of the 35 native chart types, plus four examples combining axes, areas, logarithmic scales and annotations. |
| **Graph And Bar Charts** | A four-chart dashboard comparing the same three series as lines, translucent areas, grouped columns and horizontal bars. |
| **Live Telemetry** | Timestamped percent, bytes, bytes-per-second and Celsius histories, with different chart presentations and a shared simulated capture. |

Right-click any dashboard plot, an empty chart, a gallery preview or the gallery
explorer and choose **Log Output**. Use the shared wizard to select an output;
reopen the command to inspect or change its configuration. Live snapshots append
new or revised observations rather than repeating the retained history. Each
chart owns an independent output unless its application explicitly supplies a
shared selector. Enabling **Remember After Close** restores that chart's accepted
choice when its hosting screen loads again.

Chart entries use readable text beginning with the UTC capture/publication
date and time, without a timezone suffix, followed immediately by the chart
title, measurement name, values and units. Telemetry logs its original capture
timestamps. Clearing or closing a chart releases its captured records and
deduplication metadata; the visible log itself keeps a bounded text history.

### Data Visualization Gallery

The **Gallery** tab displays six actual chart previews per page. The first page
includes a funnel, radar, pie, columns, candlesticks and a dual-axis example.
Choose a **Chart Family**, then use **Previous** and **Next** to browse that
family. Click a chart or its **Explore Example** action to open the full-size
**Explore** tab. The example selector also switches charts within the current
family. Each example includes an explanation of the data and the chart's meaning.

| Chart family | Native types | Catalog |
| --- | ---: | --- |
| Trends | 8 | Line, Spline, StepLine, FastLine, Area, SplineArea, StackedArea, StackedArea100 |
| Comparisons | 6 | Column, Bar, StackedColumn, StackedColumn100, StackedBar, StackedBar100 |
| Composition | 4 | Pie, Doughnut, Funnel, Pyramid |
| Distribution | 5 | Point, FastPoint, Bubble, ErrorBar, BoxPlot |
| Ranges | 4 | Range, SplineRange, RangeColumn, RangeBar |
| Finance | 6 | Stock, Candlestick, Renko, ThreeLineBreak, Kagi, PointAndFigure |
| Circular | 2 | Radar, Polar |
| Advanced | — | Revenue And Growth: secondary Y axis; Price And Volume Panels: aligned chart areas; Orders Of Magnitude: logarithmic axis; Annotated Service Threshold: warning band and callout |

The first seven families cover all 35 `SeriesChartType` values; Advanced adds four
compositions. Examples supply the observation shape their renderer needs,
including high/low/open/close financial values, interval limits, bubble size,
confidence bounds and box-plot statistics.

In **Explore**:

1. Toggle **Legend** and **Value Labels**, then select a palette. **Example Colors**
   restores the example's original settings and colors. Other palettes replace
   the current series and point colors.
2. Enable **3D** on a supported example. The option is disabled when the selected
   renderer does not support this presentation.
3. Hover for values and click a data point to display its series, category or X
   coordinate, and supplied Y values below the chart. Multivalue observations
   retain all their values.
4. Enable **Drag To Zoom** on a numeric chart, drag a selection, and use the axis
   scrollbars. **Reset Zoom** restores the complete range. Circular and
   part-to-whole charts disable this option.
5. Choose **Save PNG** to render the current full-size explorer chart and write
   the selected file asynchronously. The gallery preview grid is not exported.
6. Choose **C# Example** to review, copy or save a pasteable `CreateExampleChart`
   factory. It uses `Sphere10.Framework.Windows.Forms.DataVisualization` and embeds
   the current chart's complete XML configuration and sample data, including
   multiple axes, chart areas and annotations. This recreates the configured
   chart rather than supplying only a chart-type assignment.
7. Use **Reset Example** to restore the selected example's original data and
   presentation. Resize, detach and re-dock the screen to inspect the same native
   chart at different sizes.

The catalog and rendering helpers are in
[ChartGallerySamples](Screens/Charts/ChartGallerySamples.cs) and
[ChartGalleryRenderer](Screens/Charts/ChartGalleryRenderer.cs); the real screen is
[ChartGalleryScreen](Screens/ChartGalleryScreen.cs). These are new Framework
demonstrations with generated datasets. The native renderer comes from the
Microsoft/.NET Foundation DataVisualization project through the retained upstream
continuation; its original notices and licensing remain in the
[DataVisualization project](../../src/Sphere10.Framework.Windows.Forms.DataVisualization/README.md)
and [provenance record](../../src/Sphere10.Framework.Windows.Forms.DataVisualization/PROVENANCE.md).

### Graph And Bar Charts

The [Graph And Bar Charts screen](Screens/ChartTestScreen.cs) starts with 48
observations in each of three series. The upper charts show the complete retained
history as **Line** and **Area**; the lower **Column** and **Bar** charts compare
the latest six labeled periods in groups. All four controls remain present while
the scenario changes.

| Scenario | Data and presentation |
| --- | --- |
| Service Activity | Web requests, API calls and background jobs across simulated minutes, with a zero-based requests-per-minute scale. |
| Quarterly Revenue | Subscriptions, professional services and licensing across fiscal quarters, with currency formatting and grouped quarter comparisons. |
| Signed Cash Flow | Operating, investing and financing values above and below zero; both positive and negative amounts share the comparison scale. |
| Missing Observations | Rainfall at three stations; unavailable readings remain gaps, while measured dry days retain a real zero. |

Choose a **Scenario** and an interval of **250 ms**, **500 ms**, **1 sec** or
**2 sec**. **Add Sample** advances once; **Live** repeats only while the screen is
visible. Each series retains at most 120 observations. Hiding the screen pauses
the demo timer, showing it resumes a selected Live capture, and disposal releases
the timer.

Use **Legends**, **Value Labels**, **Tooltips** and **Fixed Range** to compare
presentations. Value labels apply to the category comparisons; disabling Fixed
Range lets the chart determine its Y bounds. **Missing Samples** starts a new
capture with or without simulated outages. **Reset Capture** restores the seeded
scenario. **Clear** pauses Live and removes all four datasets, showing their
centered **NO DATA** state; Add Sample starts filling them again. The status line
distinguishes captured, retained, missing and real-zero observations.

### Live Telemetry

The [Live Telemetry screen](Screens/TelemetryChartTestScreen.cs) presents four
reusable `TelemetryChart` controls over the same capture timestamps:

| Chart | Demonstrated behavior |
| --- | --- |
| Processor | Percent values, a filled area, current-reading header and fixed 0–100% scale. |
| Memory | Byte values shown on an automatic GiB scale with a line history. |
| Network Throughput | Bytes per second, compact area presentation, and formatted MiB/s hover values. |
| Temperature | Celsius values including a simulated sub-zero calibration sweep, preserving signed measurements. |

The initial display contains 80 samples. **Add Sample**, **Live** and the interval
selector control the shared simulated capture; each history retains 180 points.
**Gaps** compares continuous signals with missing observations without changing
their capture timestamps. Hover to inspect a reading and its capture time.
**Reset Capture** starts a new empty capture while retaining the Live selection;
**Clear** empties the charts and pauses Live. The timer runs only while the screen
is visible, has a handle and Live is selected; closing the screen disposes it.

In both dashboards, the screen owns capture and retention. The chart controls
render supplied snapshots and do not collect telemetry themselves.

## Hex Editor walkthrough

Open **Controls > Input > Hex Editor**. The screen hosts the real `HexEditorControl`
over three kinds of document: **Open Sample Bytes** (a writable in-memory sample of
a few hundred bytes with a little-endian record for the data inspector), **Open
File...** (in place, optionally read-only), and **Open 512 MiB Synthetic Stream**.
The synthetic document is a [SyntheticByteStream](Screens/SyntheticByteStream.cs)
whose bytes are computed from their offset, so no 512 MiB buffer exists; the
statistics line shows the stream read calls, the block cache (64 blocks of 4 KiB)
and the managed heap while you scroll, page and jump with Go To. Every 4 KiB block
starts with a readable `BLK 0000000000` header: search for the text `BLK 000000001F`
or the bytes `42 4C 4B 20` forward and backward to watch the streaming search cross
block boundaries. Type hex digits in the hex pane or characters in the text pane to
overwrite bytes; they stay highlighted until **Save** writes them back to the stream
or **Revert** discards them. Choose a number from the toolbar's **Bytes per row** list, or drag the line between the
hex pane and the text pane left or right for any other number. The control catalog also lists `HexEditorControl`,
`HexEditorView`, `HexEditorForm`, `HexEditorFindDialog` and `HexEditorGoToDialog`.

## Visual Calendar walkthrough

Open **Controls > Layout > Visual Calendar**. The screen hosts the real
`VisualCalendar` beside an `UnallocatedCalendar` tray and logs every selection,
drag, drop and resize event. The selectors above the calendar choose the view (Day,
Week or Month), the row size (hour, half hour or quarter hour, or the monthly size,
which is the Month view), the column filter, the data and the style (Pastel, Solid,
Outline or Minimal, applied to both calendars). **Resource Schedule** shows
generated appointments for ten resources over the current month with unallocated
work in the tray, and **Generate sample schedule** replaces them. **Recurring
Calendars** shows two in-memory calendars of repeating events, a personal one and a
system one, through `CalendarViewDataSource`, with a column for each calendar. They
are `MemoryCalendar<string, Color, string>` objects, and the dentist appointment's
`Decoration` gives it its own colour while the other events take their calendar's.
Disabled events are drawn in gray. Dragging or resizing an occurrence there moves its whole event, and the log shows
the changed rule in words. The column filter and the tray are disabled while the
recurring calendars are shown. The control catalog has samples for
`CalendarRecurrenceEditor` under Appointments and for `ToolStripTrackBar`,
`ToolStripCheckBox`, `ToolStripCommandMenu` and `ToolStripStartStopButton` under
Tool strip items.

## Loading Indicator gallery

Open **Controls > Feedback > Loading Indicator** to compare the four native animations:
Spokes, Dots, Arc and Pulse. The gallery shows them together in different colours.
Use the interactive preview to change the style, colour, frame interval and geometry,
and pause or restart it to inspect the appearance.

The work queue demonstrates a temporary scoped overlay and a designer-placed inline
indicator. Each explicitly simulated operation can be cancelled. Watch the queue and
status message, then repeat the operation; closing the screen must cancel
its work and release the indicator. These examples perform no network or disk work.
## Visual Grid walkthrough

Choose **Data And Collections > Data Editing > Visual Grid** to open a fresh screen each time; each tab has its own data and grid settings.

Both **Employees** and **Background Snapshot Samples** use the same designer-owned `VisualGridConfigurationContextMenu`. Change a page mode, size, sort or column width, then close and reopen without saving to check those operations stay transient. Right-click a column header and choose **Save configuration**, then reopen to check that only the clicked grid's current configuration was saved through the screen's actual settings root. **Restore defaults** uses the menu's default `RestoreOnly` policy, applying that grid's complete screen-declared defaults temporarily; reopen without saving to retain the accepted configuration, or Save to keep the defaults. The reusable menu's `DefaultsRestorePolicy` can instead select `RestoreAndSave`. Right-clicking a data row still opens its record commands.

Both grids set `EnableColumnsCommand`, so the header menu starts with **Columns...**, and right-clicking a row or the empty area below the rows offers it too. It opens the editor that **Options** uses for these grids: reorder the members with the Up/Down buttons and set **Hidden**, **Manual width** or **Stretch to fit**. OK saves the result to the screen's settings and applies it at once, as Options does; Cancel changes nothing. Reopen the screen to see the choice kept.

The **Editable Records** tab retains the employee editor and reference-picker demonstrations. Its options scroll independently when the window is short. Enable **Allow cell editing** and **CanUpdate** to edit **Address (Street)** and **Notes** immediately. The street editor creates an address when needed and preserves its other fields, which remain visible in **Location**. Turning editing or update capability off also closes an active cell editor.

Enable **Left click to deselect** to select an unselected row with one click and clear a selected row with the next click, including slow presses and quick switches between rows. When **Allow cell editing** is also enabled, double-click the editable cell or press **F2** to edit while keeping its row selected. A single click on a checkbox selects or deselects its row; double-click or **F2** changes its value.

The manual **Page Size** accepts **1–9999** in steps of one. **Delete** appears only when deletion is allowed and a row is selected.

The footer dropdown selects **Paged**, **Auto Paged** or **Single Paged**. Paged shows the
manual size and navigator; Auto Paged fits complete rows and keeps the navigator while
hiding the manual size; Single Paged displays all matching rows in one scrollable page.
The footer returns to one compact line when the screen has enough width, including
after narrowing and widening it. Columns keep their widths across page changes
and refresh; right-clicking a data row selects it before its context menu opens.

Enable **Suppress loading indicator** to refresh the main grid and dropdown
immediately without the spinner or temporary disabling. Use **Refresh Grid** to
compare this with the default loading feedback. Pending reads still join and
retain their stale-query protection in either mode.

The **Live Snapshots** tab demonstrates a separate read-only Text/Image grid backed by canonical `RefreshableBulkFetchDataSource<T,TKey>` and its normal source notification binding. **Capture Snapshot** creates 500 immutable synthetic rows on a worker, including a deliberate asynchronous capture delay. No operating-system telemetry or files are read. **Live Updates (750 ms)** repeats capture while this workspace is visible; the source owns the schedule, atomic data publication and `Changed` event. Disposal disables and drains that source before releasing its borrowed images. **Refresh Current Page** reads accepted data without another capture and demonstrates **Show Loading Feedback**; automatic source notifications always use the silent update path. The status line shows the capture and UI thread IDs. Employee sample generation also runs on a worker before its first binding.

Live updates default to `SuppressLoadingIndicator = true`, `PrepareReadOnlyCellsInBackground = true` and `AutoSizeRowsOnRefresh = false`. Keep clicking different rows or resizing while capture runs: the committed grid remains enabled, compatible native cell slots are reused, and stable row IDs transfer selection to replacement instances. **Show Loading Feedback**, **Prepare Cells On Worker**, and **Measure Rows On Each Refresh** let you compare the supported paths. The first binding still uses the grid's normal full-size loading surface.

Select a row and choose **Refresh Selected Row** to replace only that row through the source's item-refresh contract. **Simulate Disappearance** pauses automatic capture and returns null for the selected identity, removing that row while retaining the remaining page; the next complete capture restores it. Search, sorting and paging query the published snapshot rather than capturing again. **Inspect Selected Row** shows the selected sample through `VisualEntityEditorDialog.ShowReadOnlyAsync`: its properties are read-only and the dialog offers only OK and **Copy**, whose drop-down copies the row as text in another format. The **Page Mode** selector demonstrates all three modes; each grid's footer remains usable directly. Resize at different Windows scaling settings to inspect Auto Paged fitting with the deliberately mixed 18, 28 and 40 pixel images, horizontal scrollbar space and complete rows. Sort a short header such as **ID** to check that its indicator has reserved space, then resize a column and confirm its width survives later captures.

Use **Title** to try left, center and right aligned grid titles. **Image Alignment** offers all nine Drawing `ResizeAlignment` values; **Image Layout** switches between original size and the four Drawing `ResizeMethod` modes. Image columns start centered at their original size, and the sample screen owns the images for the grid's lifetime. **Select On Mouse Up** and **Left Click To Deselect** exercise selection timing and toggling during those same background updates. The employee grid continues to demonstrate editable checkbox/date/currency cells, row context commands, owned properties and the existing CRUD reference dropdown.

Open a record's edit dialog and expand **Address** to edit Street, City, State, and PostCode. For a missing address, choose **(Create new)** first. **Manager** opens a read-only CRUD dropdown configured at 520 × 300 containing the full employee data source and showing only **ID**, **Name**, and **Unsigned Int Field**. The same picker opens from an inline Manager cell. The grid fills the dropdown; **Name** is configured with `ExpandsToFit = true` to take spare width, while ID and Unsigned Int Field keep their content widths. Searching and changing pages keep the popup size stable. Resize it to check that Name follows the available width and automatic page sizing fits complete rows; selecting a row assigns that employee, **Clear** removes the manager, and **Cancel** or Escape keeps the previous value. Manager does not expand recursively. **Cancel** restores the original nested values and shared object references.

## Logging output walkthrough

Choose **Utilities > Application Utilities > Logging**. On first use the compact **Log Output** checkbox starts unchecked and exposes a `NoOpLogger` while off. Checking it opens a wizard: select **File**, **Application**, **Screen**, **Standard Output** or **Standard Error**, configure the applicable file/rolling options, choose the levels to write, set the log formatting, then review and Finish. Each step is sized to its own content. Screen output opens a detachable `LogScreen` that remains available for review after logging stops or the demo closes. Cancellation leaves output unchanged and creates no new output file. Uncheck to stop; check again to reuse the accepted configuration. **...** (Configure Log Output) opens details with Start/Stop controls, and **Change** launches the wizard without stopping output just to edit its options.

Choose **Remember After Close** in the formatting step to restore the accepted configuration and enabled choice the next time this screen opens. Unchecking Log Output before closing remembers Off while retaining those options. Leaving it on remembers On; the screen binds its application logger before explicitly restoring the selected output. Disabling Remember deletes only this logging selector's preferences. File output that cannot be reopened stays off and exposes the failure so the **...** button can repair it.

Choose a level (**Debug**, **Info**, **Warning**, **Error** or **Exception**), enter a message and click **Send**. The selected output receives the message according to its configured level filters. **Application** uses the actual owning application's logger. Standard streams are visible when the process has a console or redirected stream. File output appends to the chosen file; rolling output retains the selected total file count, including the active file.

The **TextBoxLogger Preview** receives each sent message independently of the output checkbox. It demonstrates the existing timestamped asynchronous `TextBoxLogger` alongside the new reusable selector. **Clear Preview** clears only that textbox. Unchecking Log Output completes file writes and closes its owned file; the preview continues to work. Closing the screen disposes the selected output. The same public `LogOutputSelectorControl` is available from the WinForms library to other applications.

The component plugin's finalizer closes any remaining logging and chart outputs and awaits their accepted queued writes before application shutdown. Closing a screen or gallery preview starts its output disposal immediately; the plugin retains only unfinished drains, so already-closed demonstrations also finish writing before the process exits. Borrowed application loggers keep their own lifetime.

## Demo Wizard walkthrough

Choose **Workspace > Wizard > Demo Wizard**. Each step is one group box, captioned with what it asks, and the dialog takes each step's own height. The **Name** step requires a name and the confirmation checkbox; the **Age** step requires a non-negative whole number, including zero. Invalid **Next** displays validation errors and keeps the current step and model unchanged. Accepted **Next** saves the input. Use **Previous** from the Age step to revisit and edit the name. The **No Going Back** step hides Previous, as its text says. The **Review** step shows the collected values as `Name:` and `Age:` lines, and **Finish** passes that same model to the completion action.

Automated coverage for hosting, dragging, navigation, exit, native async dialogs, CRUD grids, and wizard validation and collection is in `tests/Sphere10.Framework.Windows.Forms.Tests`:

```powershell
dotnet test tests/Sphere10.Framework.Windows.Forms.Tests/Sphere10.Framework.Windows.Forms.Tests.csproj -c Release -p:BuildRevision=0
```

`DemoPluginRegistrationTests` runs the actual two-plugin configuration and verifies all four initializers and four finalizers execute once, report through the application's logger, and remain separate from unkeyed framework tasks. `ApplicationLifecycleTests` and `ApplicationExitTests` cover splash ordering, permissions, confirmation, cancellation and finalization before the real window closes. See the [test fixture guide](../../tests/Sphere10.Framework.Windows.Forms.Tests/README.md).

`ScreenPolicyTests` covers ordered defaults, permanent close/undock protection, guarded block registration/removal, view-mode retention, and tabless Empty screen lifetimes. Run it independently with `--filter FullyQualifiedName~ScreenPolicyTests` appended to the test command above.


The application-level **Views > Toggle Screen Mode** command is also a toolbar button. It remains available when switching blocks, uses the guarded native host transition and toggles between the live single/multi-view implementations. Try it with a screen's cancellation checkbox selected to verify that vetoed changes leave the workspace intact.

**Views > Toggle Tab Icons**, also on the toolbar, flips the host's `ShowTabIcons`. In MultiView the screen tabs drop their icons and narrow to their titles, then get them back. The tab strip paints through one buffer, so switching or closing screens never shows it empty.


## Inspector preferences

Two attribute-based examples are available:

- **Utilities > Application Utilities > User Settings** declares
  `[Settings(typeof(SettingsTest.SettingsDemoScreenSettings))]` without a typed
  `ScreenSettings` override or builder settings registration. Open **Options >
  Screen Options...**, change **PreferGlobalScope**, then Apply. Its **Global
  scope** checkbox updates immediately. Reset Defaults restores false; Cancel
  discards unapplied edits. Close and reopen the screen to check persistence.
- **Workspace > Screen Hosting > CPU Inspector / GPU Inspector** declare their
  nested settings through `[Settings]` and retain a typed accessor. Their builder
  supplies matching per-registration values. These examples include nested
  settings, grids, validation and a custom editor.

Options lists only screens that have settings. **Plain Screen (No Bars)**,
**Permanent Notes** and the lifecycle-only **Settings** screen do not appear.

Open **Workspace > CPU Inspector** and **GPU Inspector**, then **Options > Screen Options...**. Both commands create the existing `ScreenHostingDesignTestScreen` with their original constructor labels and separate stable registrations. `ScreenHostingDesignTestScreen.ScreenHostingPreferences` is a nested `SettingsObject` subclass with standard .NET validation. CPU uses the shared default editor; GPU adds a custom provisional preview while retaining the same nested, collection and grid editor. Each registration supplies its own initial heading; the settings class declares Reset defaults for its detail enum, nested presentation, saved views, two named grid roles and logging section. Options metadata and defaults are available before either inspector opens.

In Screen Options, select a plugin or block and choose **Reset Defaults**. The
confirmation names the branch, its descendant scope and affected settings-page
count. Confirm, navigate elsewhere, then Apply: the default policy saves every
pending reset, including owners without editors. Repeat and Cancel to discard
unapplied resets. OK always commits all pending reset pages. The reusable native
dialog exposes one `Policy` property using `ApplicationSettingsScreenPolicy`
flags for descendant resets, noneditable targets and pending-reset Apply scope.

The **Preferences and grids** tab contains two screen-owned grids and a transient unbound comparison. Drag a column edge, change page mode/size or sort, then close and reopen: those ordinary operations do not replace accepted configuration.

The comparison grid has no saved record. The inspector demonstrates Screen Options ownership; use the [Visual Grid walkthrough](#visual-grid-walkthrough) for the separate header Save/Restore commands.

Use Screen Options to edit column order with the native collection editor's Up/Down buttons and adjust width/stretch, then Apply. All three grids also offer that editor from their right-click menus as **Columns...**: the two owned grids save the result to this screen's settings, while the comparison grid applies it until the screen closes. A computed Summary column has an explicit stable key. The Log Output selector retains its existing screen-root save behavior; remembered output starts only after the screen's logger and normal readiness/preflight path are available.

Use the **Lifecycle and draft** tab to edit the original notes, then apply preferences or switch between CPU and GPU. Preference changes update the summary and controls without replacing those operational notes. A cancelled Options page remains provisional; successful earlier Apply actions remain accepted. Turning Remember After Close off keeps transient output usable in the current session while omitting that output from persisted preferences.
