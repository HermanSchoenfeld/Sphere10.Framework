// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using Sphere10.Framework.Web.AspNetCore.Blazor.Theming;

namespace Sphere10.Framework.Web.AspNetCore.Blazor.Tests;

/// <summary>Exercises composed application examples through the real host, native commands, themes and wizard transitions.</summary>
[TestFixture]
[Explicit("Requires BlazorTesterUrl and an installed Chromium or BrowserExecutablePath.")]
[Category("Browser")]
[NonParallelizable]
public class ShowcaseBrowserTests {
	private readonly List<string> _errors = new();
	private IPlaywright _playwright;
	private IBrowser _browser;
	private IPage _page;
	private Uri _origin;

	private ILocator ActiveScreen => _page.Locator(".sphere10-screen:not([hidden])");

	private ILocator ApplicationToolbar => _page.GetByRole(AriaRole.Toolbar, new() { Name = "Application toolbar", Exact = true });

	private ILocator ApplicationCommands => _page.GetByRole(AriaRole.Navigation, new() { Name = "Application commands", Exact = true });

	[SetUp]
	public async Task SetUp() {
		var url = TestContext.Parameters.Get("BlazorTesterUrl", "");
		Assert.That(Uri.TryCreate(url, UriKind.Absolute, out _origin) && _origin.IsLoopback && _origin.Scheme is "http" or "https", Is.True,
			"Set BlazorTesterUrl to the running local tester through TestRunParameters.");
		var executable = TestContext.Parameters.Get("BrowserExecutablePath", "");
		_errors.Clear();
		_playwright = await Playwright.CreateAsync();
		_browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions {
			Headless = true,
			IgnoreDefaultArgs = new[] { "--hide-scrollbars" },
			ExecutablePath = string.IsNullOrWhiteSpace(executable) ? null : executable
		});
		_page = await _browser.NewPageAsync(new BrowserNewPageOptions { ViewportSize = new ViewportSize { Width = 1500, Height = 1000 } });
		_page.SetDefaultTimeout(15000);
		_page.PageError += (_, error) => _errors.Add(error);
		_page.Console += (_, message) => {
			if (message.Type == "error")
				_errors.Add(message.Text);
		};
		await _page.GotoAsync(new Uri(_origin, "/components/grid").AbsoluteUri);
		await _page.WaitForFunctionAsync("""
			() => {
				const grid = document.querySelector('.sphere10-screen:not([hidden]) [data-demo=grid] > .sphere10-grid > .sphere10-grid-viewport > table');
				return grid && !!grid.style.width && grid.closest('.sphere10-grid').getAttribute('aria-busy') === 'false';
			}
			""");
	}

	[TearDown]
	public async Task TearDown() {
		using var runtimeCleanup = Tools.Scope.ExecuteOnDispose(() => _playwright?.Dispose());
		await using var browserCleanup = Tools.Scope.ExecuteOnDisposeAsync<IBrowser>(static browser => browser?.DisposeAsync() ?? ValueTask.CompletedTask, _browser);
		if (_page != null && !_page.IsClosed && TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
			await AttachScreenshotAsync("failure");
		Assert.That(_errors, Is.Empty, "Showcase interactions must preserve the browser circuit without console or script errors.");
	}

	[TestCase(1500, 1000)]
	[TestCase(390, 844)]
	public async Task NativeCommandsFollowContextSupportKeyboardSubmenusAndLeaveWithTheirScreen(int width, int height) {
		await _page.SetViewportSizeAsync(width, height);
		await OpenPatternScreenAsync("Menus & commands", "[data-showcase=commands]");
		var screen = ActiveScreen.Locator("[data-showcase=commands]");
		var toolbar = ApplicationToolbar;
		var commands = ApplicationCommands;
		var preview = toolbar.GetByRole(AriaRole.Button, new() { Name = "Preview document", Exact = true });
		var export = toolbar.GetByRole(AriaRole.Button, new() { Name = "Export", Exact = true });
		Assert.That(await preview.IsDisabledAsync(), Is.True);
		Assert.That(await export.IsDisabledAsync(), Is.True);
		await screen.GetByLabel("Sample document", new() { Exact = true }).SelectOptionAsync("0");
		await screen.GetByTestId("command-selected-document").Filter(new() { HasText = "Field notes" }).WaitForAsync();
		Assert.That(await preview.IsEnabledAsync(), Is.True);
		Assert.That(await export.IsEnabledAsync(), Is.True);
		var statusLine = screen.Locator(".sphere10-screen-status-line");
		await statusLine.Filter(new() { HasText = "Field notes • 4 Sections • Draft" }).WaitForAsync();

		// The native toolbar group supports a two-level keyboard path and focus restoration.
		await export.ClickAsync();
		var exportMenu = toolbar.GetByRole(AriaRole.Group, new() { Name = "Export", Exact = true });
		var documents = exportMenu.GetByRole(AriaRole.Button, new() { Name = "Documents", Exact = true });
		await documents.FocusAsync();
		await documents.PressAsync("ArrowRight");
		var markdown = exportMenu.GetByRole(AriaRole.Button, new() { Name = "Markdown", Exact = true });
		await markdown.WaitForAsync();
		await WaitForFocusAsync(markdown);
		await markdown.PressAsync("ArrowLeft");
		await markdown.WaitForAsync(new() { State = WaitForSelectorState.Detached });
		await WaitForFocusAsync(documents);
		await documents.PressAsync("ArrowRight");
		await WaitForFocusAsync(markdown);
		await markdown.PressAsync("Enter");
		// The export runs as a screen command, which the header's loading indicator names while it lasts.
		var indicator = _page.Locator(".sphere10-loading-indicator");
		await indicator.Filter(new() { HasText = "Export Markdown…" }).WaitForAsync();
		await AttachScreenshotAsync($"commands-loading-{width}");
		await screen.GetByTestId("command-output-label").Filter(new() { HasText = "Field notes · Markdown" }).WaitForAsync();
		await indicator.WaitForAsync(new() { State = WaitForSelectorState.Detached });
		Assert.That(await screen.GetByTestId("command-output").InnerTextAsync(), Does.Contain("# Field notes").And.Contain("Audience: Operations team").And.Contain("Status: Draft"));
		Assert.That(await export.GetAttributeAsync("aria-expanded"), Is.EqualTo("false"));

		// File merges the same preview and export definitions into the application menu.
		await commands.GetByRole(AriaRole.Button, new() { Name = "File", Exact = true }).ClickAsync();
		var file = commands.GetByRole(AriaRole.Group, new() { Name = "File", Exact = true });
		await file.GetByRole(AriaRole.Button, new() { Name = "Export", Exact = true }).ClickAsync();
		await file.GetByRole(AriaRole.Button, new() { Name = "Structured data", Exact = true }).ClickAsync();
		await file.GetByRole(AriaRole.Button, new() { Name = "CSV", Exact = true }).ClickAsync();
		await screen.GetByTestId("command-output-label").Filter(new() { HasText = "Field notes · CSV" }).WaitForAsync();
		Assert.That(await screen.GetByTestId("command-output").InnerTextAsync(), Is.EqualTo("Document,Audience,Sections,Status\nField notes,Operations team,4,Draft"));
		await preview.ClickAsync();
		var dialog = _page.Locator("#modern-modal");
		await dialog.GetByRole(AriaRole.Heading, new() { Name = "Document preview", Exact = true }).WaitForAsync();
		Assert.That(await dialog.InnerTextAsync(), Does.Contain("Field notes contains 4 sections").And.Contain("Review status: draft"));
		await CloseDialogAsync();

		await screen.GetByRole(AriaRole.Checkbox, new() { Name = "Allow review actions", Exact = true }).UncheckAsync();
		await commands.GetByRole(AriaRole.Button, new() { Name = "Tools", Exact = true }).ClickAsync();
		var tools = commands.GetByRole(AriaRole.Group, new() { Name = "Tools", Exact = true });
		Assert.That(await tools.GetByRole(AriaRole.Button, new() { Name = "Mark reviewed", Exact = true }).IsDisabledAsync(), Is.True);
		Assert.That(await tools.GetByRole(AriaRole.Button, new() { Name = "Inspect command context", Exact = true }).CountAsync(), Is.Zero);
		await commands.GetByRole(AriaRole.Button, new() { Name = "Tools", Exact = true }).PressAsync("Escape");
		await screen.GetByRole(AriaRole.Checkbox, new() { Name = "Allow review actions", Exact = true }).CheckAsync();
		await screen.GetByRole(AriaRole.Checkbox, new() { Name = "Show advanced command", Exact = true }).CheckAsync();
		await commands.GetByRole(AriaRole.Button, new() { Name = "Tools", Exact = true }).ClickAsync();
		await tools.GetByRole(AriaRole.Button, new() { Name = "Inspect command context", Exact = true }).WaitForAsync();
		await tools.GetByRole(AriaRole.Button, new() { Name = "Mark reviewed", Exact = true }).ClickAsync();
		await screen.GetByTestId("command-review-state").Filter(new() { HasText = "Reviewed" }).WaitForAsync();
		await statusLine.Filter(new() { HasText = "Field notes • 4 Sections • Reviewed" }).WaitForAsync();
		await statusLine.ScrollIntoViewIfNeededAsync();
		await AttachScreenshotAsync($"commands-status-{width}");
		await commands.GetByRole(AriaRole.Button, new() { Name = "Tools", Exact = true }).ClickAsync();
		Assert.That(await tools.GetByRole(AriaRole.Button, new() { Name = "Mark reviewed", Exact = true }).IsDisabledAsync(), Is.True);
		Assert.That(await tools.GetByRole(AriaRole.Button, new() { Name = "Clear review marks", Exact = true }).IsEnabledAsync(), Is.True);
		await tools.GetByRole(AriaRole.Button, new() { Name = "Inspect command context", Exact = true }).ClickAsync();
		await dialog.GetByRole(AriaRole.Heading, new() { Name = "Command context", Exact = true }).WaitForAsync();
		Assert.That(await dialog.InnerTextAsync(), Does.Contain("Selection: Field notes").And.Contain("Reviewed documents: 1"));
		await CloseDialogAsync();
		await screen.GetByRole(AriaRole.Checkbox, new() { Name = "Show advanced command", Exact = true }).UncheckAsync();
		await commands.GetByRole(AriaRole.Button, new() { Name = "Tools", Exact = true }).ClickAsync();
		Assert.That(await tools.GetByRole(AriaRole.Button, new() { Name = "Inspect command context", Exact = true }).CountAsync(), Is.Zero);
		await commands.GetByRole(AriaRole.Button, new() { Name = "Tools", Exact = true }).PressAsync("Escape");
		Assert.That(await screen.GetByTestId("command-activity").Locator("li").CountAsync(), Is.EqualTo(6));
		await VerifyContainmentAsync();
		await AttachScreenshotAsync($"commands-{width}");

		var panelId = await screen.EvaluateAsync<string>("element => element.closest('[role=tabpanel]').id");
		await OpenPatternScreenAsync("Theme studio", "[data-demo=theme-studio]");
		Assert.That(await toolbar.GetByRole(AriaRole.Button, new() { Name = "Preview document", Exact = true }).CountAsync(), Is.Zero);
		Assert.That(await toolbar.GetByRole(AriaRole.Button, new() { Name = "Export", Exact = true }).CountAsync(), Is.Zero);
		Assert.That(await commands.GetByRole(AriaRole.Button, new() { Name = "Tools", Exact = true }).CountAsync(), Is.Zero, "Tools is contributed only while its owning commands screen is active.");
		await _page.GetByRole(AriaRole.Tab, new() { Name = "Menus & commands", Exact = true }).ClickAsync();
		await screen.WaitForAsync();
		Assert.That(await screen.EvaluateAsync<string>("element => element.closest('[role=tabpanel]').id"), Is.EqualTo(panelId));
		Assert.That(await screen.GetByLabel("Sample document", new() { Exact = true }).InputValueAsync(), Is.EqualTo("0"));
		Assert.That(await screen.GetByTestId("command-review-state").InnerTextAsync(), Is.EqualTo("Reviewed"));
	}

	[Test]
	public async Task PowerUserRecordsUseIconCommandsACompactGridAndASelectionBoundDetailSplit() {
		await OpenPatternScreenAsync("Power-user records", "[data-showcase=records]");
		var screen = ActiveScreen.Locator("[data-showcase=records]");
		var toolbar = ApplicationToolbar;
		var open = toolbar.GetByRole(AriaRole.Button, new() { Name = "Open Product", Exact = true });
		var create = toolbar.GetByRole(AriaRole.Button, new() { Name = "New Product", Exact = true });

		// Icon-only toolbar commands carry their caption as tooltip; the opted-in command shows its text.
		Assert.That(await open.GetAttributeAsync("title"), Is.EqualTo("Open Product"));
		Assert.That((await open.InnerTextAsync()).Trim(), Is.Empty);
		Assert.That(await open.IsDisabledAsync(), Is.True);
		Assert.That(await create.InnerTextAsync(), Does.Contain("New Product"));
		var master = screen.Locator(".sphere10-split-panel1 > .sphere10-grid");
		Assert.That(await master.GetAttributeAsync("class"), Does.Contain("sphere10-grid-compact"));
		Assert.That(await master.Locator(":scope > .sphere10-grid-toolbar").CountAsync(), Is.Zero);
		Assert.That(await master.Locator(":scope > .sphere10-grid-footer").CountAsync(), Is.Zero);
		Assert.That(await master.Locator("caption").CountAsync(), Is.Zero);
		var rows = master.Locator(":scope > .sphere10-grid-viewport > table > tbody > tr[aria-selected]");
		await rows.First.WaitForAsync();
		var count = await rows.CountAsync();
		Assert.That(count, Is.EqualTo(12));
		var rowHeight = (await rows.First.BoundingBoxAsync()).Height;
		Assert.That(rowHeight, Is.LessThan(30), "Compact rows are tight.");
		var panel = await screen.Locator(".sphere10-split-panel1").BoundingBoxAsync();
		Assert.That((await master.BoundingBoxAsync()).Height, Is.EqualTo(panel.Height).Within(2), "A filling grid stretches to its split panel.");

		// Selecting a row binds the detail panel and enables the screen's commands without NotifyScreenChanged.
		await rows.Nth(1).Locator("td").First.ClickAsync();
		var detail = screen.GetByTestId("records-detail");
		await detail.GetByRole(AriaRole.Group, new() { Name = "Product", Exact = true }).WaitForAsync();
		var selectedName = await rows.Nth(1).Locator("td").First.InnerTextAsync();
		Assert.That(await detail.GetByLabel("Name", new() { Exact = true }).InnerTextAsync(), Is.EqualTo(selectedName));
		await _page.WaitForFunctionAsync("() => !document.querySelector('[role=toolbar] button[title=\"Open Product\"]').disabled");
		Assert.That(await detail.Locator(".sphere10-grid tbody tr[aria-selected]").CountAsync(), Is.EqualTo(3), "The detail shows the product's editions.");
		var nameLabel = detail.Locator("label", new() { HasText = "Name" }).First;
		Assert.That(await nameLabel.EvaluateAsync<string>("label => getComputedStyle(label, '::after').content"), Is.EqualTo("none"),
			"Labels sit above their controls (owner, 18 November 2026), so only an inline field grid adds a colon.");
		Assert.That((await nameLabel.BoundingBoxAsync()).Height, Is.LessThan(24), "Field rows are about a compact grid row high.");
		await AttachScreenshotAsync("records-selected");

		// Row icons open and delete; double-click opens; the header holds the reload icon.
		var openRow = rows.Nth(1).GetByRole(AriaRole.Button, new() { Name = "Open", Exact = true });
		Assert.That(await openRow.GetAttributeAsync("title"), Is.EqualTo("Open"));
		await openRow.ClickAsync();
		var dialog = _page.Locator("#modern-modal");
		await dialog.GetByRole(AriaRole.Heading, new() { Name = "Open Product", Exact = true }).WaitForAsync();
		Assert.That(await dialog.InnerTextAsync(), Does.Contain(selectedName));
		await CloseDialogAsync();
		await rows.Nth(2).Locator("td").First.DblClickAsync();
		await dialog.GetByRole(AriaRole.Heading, new() { Name = "Open Product", Exact = true }).WaitForAsync();
		await CloseDialogAsync();
		await master.Locator("thead").GetByRole(AriaRole.Button, new() { Name = "Reload", Exact = true }).ClickAsync();
		await rows.First.WaitForAsync();
		// The grid's built-in icon Delete confirms through the confirmation dialog.
		await rows.Nth(0).GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
		await dialog.GetByText("Delete the selected item?", new() { Exact = true }).WaitForAsync();
		Assert.That(await master.Locator("[aria-label='Confirm deletion']").CountAsync(), Is.Zero, "Icon-style grids do not use the inline confirmation bar.");
		await dialog.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
		await dialog.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
		await _page.WaitForFunctionAsync("() => document.querySelectorAll('[data-showcase=records] .sphere10-split-panel1 > .sphere10-grid > .sphere10-grid-viewport > table > tbody > tr[aria-selected]').length === 11");

		// The screen's File items merge into the standard File menu and its Product menu follows it.
		await ApplicationCommands.GetByRole(AriaRole.Button, new() { Name = "File", Exact = true }).ClickAsync();
		var file = ApplicationCommands.GetByRole(AriaRole.Group, new() { Name = "File", Exact = true });
		await file.GetByRole(AriaRole.Button, new() { Name = "New Product", Exact = true }).WaitForAsync();
		Assert.That(await file.GetByRole(AriaRole.Button, new() { Name = "Exit application", Exact = true }).CountAsync(), Is.EqualTo(1), "Application File items remain.");
		await AttachScreenshotAsync("records-file-menu");
		await ApplicationCommands.GetByRole(AriaRole.Button, new() { Name = "File", Exact = true }).PressAsync("Escape");
		var menus = await ApplicationCommands.Locator(".sphere10-menu-button").AllInnerTextsAsync();
		Assert.That(menus.Take(2), Is.EqualTo(new[] { "File", "View" }));
		Assert.That(menus, Does.Contain("Product"));

		// Dragging the splitter resizes the panels.
		var splitter = screen.GetByRole(AriaRole.Separator, new() { Name = "Resize product detail", Exact = true });
		var before = (await screen.Locator(".sphere10-split-panel1").BoundingBoxAsync()).Height;
		var grip = await splitter.BoundingBoxAsync();
		await _page.Mouse.MoveAsync(grip.X + grip.Width / 2, grip.Y + grip.Height / 2);
		await _page.Mouse.DownAsync();
		await _page.Mouse.MoveAsync(grip.X + grip.Width / 2, grip.Y + grip.Height / 2 - 90, new() { Steps = 6 });
		await _page.Mouse.UpAsync();

		// The drag reports its position to .NET once, which re-renders the splitter's value and keeps the new layout.
		await _page.WaitForFunctionAsync("() => document.querySelector('[data-showcase=records] [role=separator]')?.getAttribute('aria-valuenow') !== '55'");
		var after = (await screen.Locator(".sphere10-split-panel1").BoundingBoxAsync()).Height;
		Assert.That(after, Is.LessThan(before - 60), "Dragging the splitter up shrinks the master panel.");
		await VerifyContainmentAsync();
		await AttachScreenshotAsync("records-resized");

		// Commands leave with their screen.
		await OpenPatternScreenAsync("Theme studio", "[data-demo=theme-studio]");
		Assert.That(await toolbar.GetByRole(AriaRole.Button, new() { Name = "Open Product", Exact = true }).CountAsync(), Is.Zero);
		Assert.That(await ApplicationCommands.GetByRole(AriaRole.Button, new() { Name = "Product", Exact = true }).CountAsync(), Is.Zero);
	}

	[Test]
	public async Task NewProductWizardAsksForTheProductReviewsItAndAddsIt() {
		await OpenPatternScreenAsync("Power-user records", "[data-showcase=records]");
		var screen = ActiveScreen.Locator("[data-showcase=records]");
		var rows = screen.Locator(".sphere10-split-panel1 > .sphere10-grid > .sphere10-grid-viewport > table > tbody > tr[aria-selected]");
		await rows.First.WaitForAsync();
		var count = await rows.CountAsync();
		await ApplicationToolbar.GetByRole(AriaRole.Button, new() { Name = "New Product", Exact = true }).ClickAsync();
		var dialog = _page.Locator("#modern-modal");

		// One group box per step: the product's fields, then the review of its values.
		await WaitForWizardStepAsync(dialog, "Product");
		await dialog.GetByRole(AriaRole.Button, new() { Name = "Next", Exact = true }).ClickAsync();
		await dialog.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Name is required." }).WaitForAsync();
		await dialog.GetByLabel("Name", new() { Exact = true }).FillAsync("Browser Product");
		await dialog.GetByLabel("Code", new() { Exact = true }).FillAsync("brw");
		await dialog.GetByRole(AriaRole.Radiogroup, new() { Name = "Status", Exact = true })
			.GetByRole(AriaRole.Radio, new() { Name = "Retired", Exact = true }).CheckAsync();
		await AttachScreenshotAsync("new-product");
		await NextWizardStepAsync(dialog, "Next", "Review Product");
		var review = await dialog.Locator(".wizard-content").InnerTextAsync();
		Assert.That(review, Does.Contain("Browser Product").And.Contain("BRW").And.Contain("1.0.0").And.Contain("Retired"));
		await AttachScreenshotAsync("new-product-review");
		await dialog.GetByRole(AriaRole.Button, new() { Name = "Create", Exact = true }).ClickAsync();
		await dialog.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
		await screen.Locator(".sphere10-split-panel1").GetByRole(AriaRole.Cell, new() { Name = "Browser Product", Exact = true }).WaitForAsync();
		Assert.That(await rows.CountAsync(), Is.EqualTo(count + 1));
	}

	[TestCase("dark", 1500, 1000)]
	[TestCase("dark", 390, 844)]
	[TestCase("landkit", 1500, 1000)]
	[TestCase("landkit", 390, 844)]
	public async Task ThemeStudioPreservesDraftAndKeyboardChartSelectionAcrossPresets(string themeId, int width, int height) {
		await _page.SetViewportSizeAsync(width, height);
		await OpenPatternScreenAsync("Theme studio", "[data-demo=theme-studio]");
		var studio = ActiveScreen.Locator("[data-demo=theme-studio]");
		var panelId = await studio.EvaluateAsync<string>("element => element.closest('[role=tabpanel]').id");
		await studio.GetByLabel("Release title", new() { Exact = true }).FillAsync("Accessible autumn release");
		await studio.GetByLabel("Team note", new() { Exact = true }).FillAsync("Review the keyboard interactions before sharing.");
		await studio.GetByRole(AriaRole.Checkbox, new() { Name = "Send review reminders", Exact = true }).UncheckAsync();
		await studio.GetByRole(AriaRole.Combobox, new() { Name = "Preview period", Exact = true }).SelectOptionAsync("previous");
		var week = studio.GetByRole(AriaRole.Button, new() { Name = "Week 2, 16 completed items", Exact = true });
		await week.FocusAsync();
		await week.PressAsync("Enter");
		await studio.GetByTestId("studio-week").Filter(new() { HasText = "Week 2 · 16 completed items · Last month" }).WaitForAsync();
		var definition = ThemeCatalog.All.Single(theme => theme.Id == themeId);
		await studio.GetByRole(AriaRole.Button, new() { Name = $"Use {definition.Name}", Exact = true }).ClickAsync();
		await WaitForThemeAsync(themeId);
		Assert.That(await studio.GetByLabel("Release title", new() { Exact = true }).InputValueAsync(), Is.EqualTo("Accessible autumn release"));
		Assert.That(await studio.GetByLabel("Team note", new() { Exact = true }).InputValueAsync(), Is.EqualTo("Review the keyboard interactions before sharing."));
		Assert.That(await studio.GetByRole(AriaRole.Checkbox, new() { Name = "Send review reminders", Exact = true }).IsCheckedAsync(), Is.False);
		Assert.That(await week.GetAttributeAsync("aria-pressed"), Is.EqualTo("true"));
		Assert.That(await studio.EvaluateAsync<string>("element => element.closest('[role=tabpanel]').id"), Is.EqualTo(panelId));
		Assert.That(await studio.GetByTestId("studio-active-theme").InnerTextAsync(), Is.EqualTo(definition.Name));
		await VerifyContainmentAsync();
		await AttachScreenshotAsync($"theme-studio-{themeId}-{width}");
		await studio.GetByRole(AriaRole.Button, new() { Name = "Preview release", Exact = true }).ClickAsync();
		var dialog = _page.Locator("#modern-modal");
		await dialog.GetByRole(AriaRole.Heading, new() { Name = "Release preview", Exact = true }).WaitForAsync();
		Assert.That(await dialog.InnerTextAsync(), Does.Contain("Accessible autumn release").And.Contain("Week 2: 16 completed items").And.Contain("paused"));
		var bounds = await dialog.Locator(".modal-content").BoundingBoxAsync();
		Assert.That(bounds.X, Is.GreaterThanOrEqualTo(-1));
		Assert.That(bounds.X + bounds.Width, Is.LessThanOrEqualTo(width + 1));
		await AttachScreenshotAsync($"theme-studio-preview-{themeId}-{width}");
		await CloseDialogAsync();
		await ApplicationToolbar.GetByRole(AriaRole.Combobox, new() { Name = "Theme", Exact = true }).SelectOptionAsync("classic-blue");
		await WaitForThemeAsync("classic-blue");
		Assert.That(await studio.GetByTestId("studio-title-preview").InnerTextAsync(), Is.EqualTo("Accessible autumn release"));
		Assert.That(await studio.GetByTestId("studio-week").InnerTextAsync(), Is.EqualTo("Week 2 · 16 completed items · Last month"));
	}

	[TestCase(1500, 1000)]
	[TestCase(390, 844)]
	public async Task CollectionCardsAndTableShareFilteringAndKeyedEditorsPreserveSaveDiscardGuards(int width, int height) {
		await _page.SetViewportSizeAsync(width, height);
		await OpenPatternScreenAsync("Cards & collections", "[data-showcase=cards]");
		var gallery = ActiveScreen.Locator("[data-showcase=cards]");
		await gallery.GetByRole(AriaRole.Button, new() { Name = "Select Coastal notes", Exact = true }).ClickAsync();
		await gallery.GetByRole(AriaRole.Button, new() { Name = "Select Coastal notes", Exact = true }).And(_page.Locator("[aria-pressed=true]")).WaitForAsync();
		Assert.That(await gallery.GetByRole(AriaRole.Button, new() { Name = "Select Coastal notes", Exact = true }).GetAttributeAsync("aria-pressed"), Is.EqualTo("true"));
		await VerifyContainmentAsync();
		await AttachScreenshotAsync($"collection-cards-{width}");
		await gallery.GetByRole(AriaRole.Button, new() { Name = "Open Coastal notes", Exact = true }).ClickAsync();
		var detail = ActiveScreen.Locator("[data-showcase=collection-detail][data-collection-id=coastal-notes]");
		await detail.WaitForAsync();
		var panelId = await detail.EvaluateAsync<string>("element => element.closest('[role=tabpanel]').id");
		Assert.That(await detail.GetByRole(AriaRole.Button, new() { Name = "Save collection", Exact = true }).IsDisabledAsync(), Is.True);
		await detail.GetByLabel("Collection name", new() { Exact = true }).FillAsync("Tidal study");
		await detail.GetByLabel("Owner", new() { Exact = true }).FillAsync("Pat Chen");
		await detail.GetByText("Unsaved collection changes", new() { Exact = true }).WaitForAsync();
		Assert.That(await detail.GetByRole(AriaRole.Button, new() { Name = "Back to collections", Exact = true }).IsDisabledAsync(), Is.True);
		await _page.GetByRole(AriaRole.Button, new() { Name = "Close Tidal study", Exact = true }).ClickAsync();
		await _page.GetByRole(AriaRole.Tab, new() { Name = "Creative collections", Exact = true }).ClickAsync();

		// Saving provides a circuit round trip after both rejected leave operations.
		await ApplicationToolbar.GetByRole(AriaRole.Button, new() { Name = "Save collection", Exact = true }).ClickAsync();
		await detail.GetByText("Collection saved. The gallery and table now show these values.", new() { Exact = true }).WaitForAsync();
		Assert.That(await detail.EvaluateAsync<string>("element => element.closest('[role=tabpanel]').id"), Is.EqualTo(panelId));
		Assert.That(await _page.GetByRole(AriaRole.Tab, new() { Name = "Tidal study", Exact = true }).GetAttributeAsync("aria-selected"), Is.EqualTo("true"));
		await detail.GetByRole(AriaRole.Button, new() { Name = "Back to collections", Exact = true }).ClickAsync();
		await gallery.WaitForAsync();
		await gallery.GetByLabel("Search collections", new() { Exact = true }).FillAsync("Tidal study");
		await gallery.GetByRole(AriaRole.Button, new() { Name = "Search", Exact = true }).ClickAsync();
		await gallery.Locator("article[data-collection-id=coastal-notes]").GetByRole(AriaRole.Heading, new() { Name = "Tidal study", Exact = true }).WaitForAsync();
		Assert.That(await gallery.Locator("article[data-collection-id]").CountAsync(), Is.EqualTo(1));
		Assert.That(await gallery.Locator("article[data-collection-id=coastal-notes]").InnerTextAsync(), Does.Contain("Pat Chen"));
		await gallery.GetByRole(AriaRole.Group, new() { Name = "Collection presentation", Exact = true })
			.GetByRole(AriaRole.Button, new() { Name = "Table", Exact = true }).ClickAsync();
		var table = gallery.Locator("#collection-table");
		await table.GetByRole(AriaRole.Cell, new() { Name = "Tidal study", Exact = true }).WaitForAsync();
		Assert.That(await table.GetByRole(AriaRole.Cell, new() { Name = "Pat Chen", Exact = true }).CountAsync(), Is.EqualTo(1));
		Assert.That(await gallery.GetByLabel("Search collections", new() { Exact = true }).InputValueAsync(), Is.EqualTo("Tidal study"));
		await VerifyContainmentAsync();
		await AttachScreenshotAsync($"collection-table-{width}");
		await gallery.GetByRole(AriaRole.Group, new() { Name = "Collection presentation", Exact = true })
			.GetByRole(AriaRole.Button, new() { Name = "Cards", Exact = true }).ClickAsync();
		await gallery.GetByRole(AriaRole.Button, new() { Name = "Open Tidal study", Exact = true }).ClickAsync();
		await detail.WaitForAsync();
		Assert.That(await detail.EvaluateAsync<string>("element => element.closest('[role=tabpanel]').id"), Is.EqualTo(panelId), "Reopening one ID must reuse its retained editor tab.");
		Assert.That(await _page.GetByRole(AriaRole.Tab, new() { Name = "Tidal study", Exact = true }).CountAsync(), Is.EqualTo(1));
		await detail.GetByLabel("Owner", new() { Exact = true }).FillAsync("Discard this owner");
		await ApplicationCommands.GetByRole(AriaRole.Button, new() { Name = "File", Exact = true }).ClickAsync();
		await ApplicationCommands.GetByRole(AriaRole.Group, new() { Name = "File", Exact = true })
			.GetByRole(AriaRole.Button, new() { Name = "Discard changes", Exact = true }).ClickAsync();
		await detail.GetByText("Changes discarded. The last saved values have been restored.", new() { Exact = true }).WaitForAsync();
		Assert.That(await detail.GetByLabel("Owner", new() { Exact = true }).InputValueAsync(), Is.EqualTo("Pat Chen"));
		Assert.That(await ApplicationToolbar.GetByRole(AriaRole.Button, new() { Name = "Save collection", Exact = true }).IsDisabledAsync(), Is.True);
		await VerifyContainmentAsync();
		await AttachScreenshotAsync($"collection-editor-{width}");
		await detail.GetByRole(AriaRole.Button, new() { Name = "Back to collections", Exact = true }).ClickAsync();
		await gallery.GetByRole(AriaRole.Button, new() { Name = "Clear", Exact = true }).ClickAsync();
		await gallery.GetByRole(AriaRole.Button, new() { Name = "Open Field guide", Exact = true }).ClickAsync();
		var otherDetail = ActiveScreen.Locator("[data-showcase=collection-detail][data-collection-id=field-guide]");
		await otherDetail.WaitForAsync();
		Assert.That(await otherDetail.EvaluateAsync<string>("element => element.closest('[role=tabpanel]').id"), Is.Not.EqualTo(panelId));
		Assert.That(await _page.GetByRole(AriaRole.Tab, new() { Name = "Tidal study", Exact = true }).CountAsync(), Is.EqualTo(1));
	}

	[TestCase(false, 1500, 1000)]
	[TestCase(false, 390, 844)]
	[TestCase(true, 1500, 1000)]
	[TestCase(true, 390, 844)]
	public async Task GuidedWizardValidatesReturnsFromDetourChangesBranchAndCommitsOneSnapshot(bool modal, int width, int height) {
		await _page.SetViewportSizeAsync(width, height);
		await OpenPatternScreenAsync("Guided workflows", "[data-demo=guided-wizards]");
		var example = ActiveScreen.Locator("[data-demo=guided-wizards]");
		var launcher = example.GetByRole(AriaRole.Button, new() { Name = modal ? "Open dialog wizard" : "Start embedded wizard", Exact = true });
		await launcher.ClickAsync();
		var host = modal ? _page.Locator("#modern-modal") : example.Locator("section[aria-label='Embedded workspace wizard']");
		var phase = $"wizard-{(modal ? "modal" : "embedded")}-{width}";

		// Each step asks one thing in exactly one group box whose legend names it, with no heading of its own.
		await WaitForWizardStepAsync(host, "Workspace Name");
		await AttachScreenshotAsync($"{phase}-name");
		await host.GetByRole(AriaRole.Button, new() { Name = "Next", Exact = true }).ClickAsync();
		await host.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Enter a workspace name before continuing." }).WaitForAsync();
		await host.GetByLabel("Name", new() { Exact = true }).FillAsync("Browser workspace");
		await NextWizardStepAsync(host, "Next", "Workspace Mode");
		await host.GetByRole(AriaRole.Radio, new() { Name = "Team", Exact = true }).CheckAsync();
		await AttachScreenshotAsync($"{phase}-mode");

		// Team injects its reviewers straight after the mode.
		await NextWizardStepAsync(host, "Next", "Team Reviewers");
		await host.GetByRole(AriaRole.Button, new() { Name = "Next", Exact = true }).ClickAsync();
		await host.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Enter at least one reviewer for a team workspace." }).WaitForAsync();
		await host.GetByLabel("Reviewers", new() { Exact = true }).FillAsync("Alex Morgan, Sam Rivera");
		await AttachScreenshotAsync($"{phase}-reviewers");

		// The preset detour replaces the remaining path with the chooser, whose Finish-position Apply Preset returns.
		await NextWizardStepAsync(host, "Next", "Starting Preset");
		await AttachScreenshotAsync($"{phase}-starting-preset");
		await NextWizardStepAsync(host, "Choose Preset", "Choose Preset");
		await host.GetByRole(AriaRole.Button, new() { Name = "Apply Preset", Exact = true }).ClickAsync();
		await host.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Choose a preset, or use Back to keep your settings." }).WaitForAsync();
		await host.GetByRole(AriaRole.Radiogroup, new() { Name = "Workspace presets", Exact = true })
			.GetByRole(AriaRole.Radio, new() { Name = "Collaborative", Exact = true }).CheckAsync();
		await AttachScreenshotAsync($"{phase}-preset-chooser");
		await NextWizardStepAsync(host, "Apply Preset", "Starting Preset");
		Assert.That(await host.GetByTestId("workspace-starting-preset").InnerTextAsync(), Is.EqualTo("Collaborative"));
		Assert.That(await example.GetByTestId("workspace-result").InnerTextAsync(), Does.Contain("Successful completions: 0"),
			"Returning from a Finish-position detour must not complete the parent wizard.");

		// The preset filled in the settings, one step each.
		await NextWizardStepAsync(host, "Next", "Workspace Capacity");
		Assert.That(await host.GetByLabel("Capacity", new() { Exact = true }).InputValueAsync(), Is.EqualTo("12"));
		await AttachScreenshotAsync($"{phase}-capacity");
		await NextWizardStepAsync(host, "Next", "Workspace Access");
		Assert.That(await host.GetByRole(AriaRole.Radio, new() { Name = "Anyone In The Organization", Exact = true }).IsCheckedAsync(), Is.True);
		await AttachScreenshotAsync($"{phase}-access");
		await NextWizardStepAsync(host, "Next", "Weekly Digest");
		Assert.That(await host.GetByRole(AriaRole.Checkbox, new() { Name = "Send a weekly activity digest", Exact = true }).IsCheckedAsync(), Is.True);
		await AttachScreenshotAsync($"{phase}-digest");
		await NextWizardStepAsync(host, "Next", "Review Workspace");
		Assert.That(await host.Locator(".workspace-review").InnerTextAsync(), Does.Contain("Alex Morgan, Sam Rivera").And.Contain("Anyone In The Organization"));

		// Back keeps every value; changing to Solo removes the Team branch.
		await NextWizardStepAsync(host, "Back", "Weekly Digest");
		await NextWizardStepAsync(host, "Back", "Workspace Access");
		await NextWizardStepAsync(host, "Back", "Workspace Capacity");
		await NextWizardStepAsync(host, "Back", "Starting Preset");
		await NextWizardStepAsync(host, "Back", "Team Reviewers");
		Assert.That(await host.GetByLabel("Reviewers", new() { Exact = true }).InputValueAsync(), Is.EqualTo("Alex Morgan, Sam Rivera"));
		await NextWizardStepAsync(host, "Back", "Workspace Mode");
		Assert.That(await host.GetByRole(AriaRole.Radio, new() { Name = "Team", Exact = true }).IsCheckedAsync(), Is.True);
		await host.GetByRole(AriaRole.Radio, new() { Name = "Solo", Exact = true }).CheckAsync();
		await NextWizardStepAsync(host, "Back", "Workspace Name");
		Assert.That(await host.GetByLabel("Name", new() { Exact = true }).InputValueAsync(), Is.EqualTo("Browser workspace"));
		await NextWizardStepAsync(host, "Next", "Workspace Mode");
		await NextWizardStepAsync(host, "Next", "Starting Preset");
		await NextWizardStepAsync(host, "Next", "Workspace Capacity");
		await NextWizardStepAsync(host, "Next", "Workspace Access");
		await NextWizardStepAsync(host, "Next", "Weekly Digest");
		await NextWizardStepAsync(host, "Next", "Review Workspace");
		Assert.That(await host.Locator(".workspace-review .sphere10-field-label").AllTextContentsAsync(), Does.Not.Contain("Reviewers"),
			"Changing to Solo must remove the obsolete Team branch.");
		await host.GetByRole(AriaRole.Button, new() { Name = "Create Workspace", Exact = true }).ClickAsync();
		await host.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Confirm that you have reviewed the settings" }).WaitForAsync();
		await host.GetByRole(AriaRole.Checkbox, new() { Name = "I have reviewed these settings", Exact = true }).CheckAsync();
		await VerifyContainmentAsync();
		await AttachScreenshotAsync($"{phase}-review");
		await host.GetByRole(AriaRole.Button, new() { Name = "Create Workspace", Exact = true }).ClickAsync();
		await host.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
		await example.GetByTestId("workspace-result").Filter(new() { HasText = "Workspace 'Browser workspace' completed." }).WaitForAsync();
		Assert.That(await example.GetByTestId("workspace-result").InnerTextAsync(), Does.Contain("Successful completions: 1"));
		var snapshot = example.GetByTestId("workspace-snapshot");
		Assert.That(await snapshot.InnerTextAsync(), Does.Contain("Browser workspace").And.Contain("Solo").And.Contain("12 people").And.Contain("Collaborative"));
		Assert.That(await snapshot.Locator("dt").AllTextContentsAsync(), Does.Not.Contain("Reviewers"));
		await launcher.ClickAsync();
		await WaitForWizardStepAsync(host, "Workspace Name");
		Assert.That(await host.GetByLabel("Name", new() { Exact = true }).InputValueAsync(), Is.Empty, "A fresh run must use its own draft.");
		await host.GetByLabel("Name", new() { Exact = true }).FillAsync("Cancel this draft");
		await host.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).ClickAsync();
		await host.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
		await example.GetByTestId("workspace-result").Filter(new() { HasText = "Setup cancelled. Latest completed workspace kept." }).WaitForAsync();
		Assert.That(await example.GetByTestId("workspace-result").InnerTextAsync(), Does.Contain("Successful completions: 1"));
		Assert.That(await snapshot.InnerTextAsync(), Does.Contain("Browser workspace").And.Not.Contain("Cancel this draft"));
		Assert.That(await _page.Locator(".modal-backdrop").CountAsync(), Is.Zero);
		await VerifyContainmentAsync();
		await AttachScreenshotAsync($"wizard-{(modal ? "modal" : "embedded")}-{width}-completed");
	}

	[Test]
	public async Task BlockIconsCanBrowseMenusOrActivateDefaultScreensWithoutLosingRetainedState() {
		var blocks = _page.GetByRole(AriaRole.Navigation, new() { Name = "Application blocks", Exact = true });
		await blocks.GetByRole(AriaRole.Button, new() { Name = "Workspace", Exact = true }).ClickAsync();
		await _page.GetByRole(AriaRole.Complementary, new() { Name = "Application navigation", Exact = true })
			.GetByRole(AriaRole.Button, new() { Name = "Overview", Exact = true }).ClickAsync();
		await ActiveScreen.GetByRole(AriaRole.Heading, new() { Name = "ApplicationBlock workspace", Exact = true }).WaitForAsync();
		var activation = ActiveScreen.GetByRole(AriaRole.Checkbox, new() { Name = "Activate the block's default screen", Exact = true });
		Assert.That(await activation.IsCheckedAsync(), Is.False);
		await ActiveScreen.GetByRole(AriaRole.Button, new() { Name = "Increment", Exact = true }).ClickAsync();
		await ActiveScreen.GetByText("Counter: 1", new() { Exact = true }).WaitForAsync();
		var panelId = await ActiveScreen.GetAttributeAsync("id");
		await blocks.GetByRole(AriaRole.Button, new() { Name = "Application patterns", Exact = true }).ClickAsync();
		await blocks.GetByRole(AriaRole.Button, new() { Name = "Application patterns", Exact = true }).And(_page.Locator("[aria-current=page]")).WaitForAsync();
		Assert.That(await ActiveScreen.GetAttributeAsync("id"), Is.EqualTo(panelId), "Browsing a block changes its navigation while retaining the active screen.");
		await activation.CheckAsync();
		await ActiveScreen.GetByText("Selecting a block opens its default screen.", new() { Exact = true }).WaitForAsync();
		await blocks.GetByRole(AriaRole.Button, new() { Name = "Workspace", Exact = true }).ClickAsync();
		await ActiveScreen.GetByText("Counter: 1", new() { Exact = true }).WaitForAsync();
		await blocks.GetByRole(AriaRole.Button, new() { Name = "Application patterns", Exact = true }).ClickAsync();
		await ActiveScreen.Locator("[data-showcase=cards]").WaitForAsync();
		Assert.That(await _page.GetByRole(AriaRole.Tab, new() { Name = "Creative collections", Exact = true }).GetAttributeAsync("aria-selected"), Is.EqualTo("true"));
		await blocks.GetByRole(AriaRole.Button, new() { Name = "Workspace", Exact = true }).ClickAsync();
		await ActiveScreen.GetByText("Counter: 1", new() { Exact = true }).WaitForAsync();
		Assert.That(await ActiveScreen.GetAttributeAsync("id"), Is.EqualTo(panelId));
		Assert.That(await activation.IsCheckedAsync(), Is.True);
		await activation.UncheckAsync();
		await AttachScreenshotAsync("block-activation");
	}

	/// <summary>
	/// The tester turns on the command bar's layout options (owner, 28 December 2026). A menu is as wide as its longest entry, within
	/// its limit, and is moved back inside the window when it opens beside the edge. A toolbar that wraps draws no separator at the
	/// start or end of a row, and each row starts at the toolbar's edge.
	/// </summary>
	[Test]
	public async Task MenusFitTheirLongestEntryAndAWrappedToolbarDrawsNoSeparatorAtARowEdge() {
		await OpenPatternScreenAsync("Menus & commands", "[data-showcase=commands]");
		var commands = ApplicationCommands;

		// Tools holds an entry longer than a menu of the fixed width shows on one line. The menu grows to it and no entry wraps.
		var toolsButton = commands.GetByRole(AriaRole.Button, new() { Name = "Tools", Exact = true });
		await toolsButton.ClickAsync();
		var tools = commands.GetByRole(AriaRole.Group, new() { Name = "Tools", Exact = true });
		await tools.GetByRole(AriaRole.Button, new() { Name = "Add the review summary to the activity list", Exact = true }).WaitForAsync();
		var menu = await tools.EvaluateAsync<double[]>("""
			menu => {
				const heights = Array.from(menu.querySelectorAll(':scope > button'), button => button.getBoundingClientRect().height);
				const unit = parseFloat(getComputedStyle(document.documentElement).fontSize);
				return [menu.getBoundingClientRect().width, 13 * unit, 24 * unit, Math.min(...heights), Math.max(...heights)];
			}
			""");
		Assert.That(menu[0], Is.GreaterThan(menu[1] + 20).And.LessThanOrEqualTo(menu[2] + 1), "The menu is wider than the fixed width and within its limit.");
		Assert.That(menu[4], Is.EqualTo(menu[3]).Within(1), "Every entry keeps to one line.");
		await AttachScreenshotAsync("menu-fits-entries");
		await toolsButton.PressAsync("Escape");
		await tools.WaitForAsync(new() { State = WaitForSelectorState.Detached });

		// With the menus at the window's right edge, the last one would pass it. It is moved back inside.
		await commands.EvaluateAsync("strip => strip.style.justifyContent = 'flex-end'");
		var lastButton = commands.Locator(".sphere10-menu-button").Last;
		await lastButton.ClickAsync();
		var last = commands.Locator(".sphere10-command-menu");
		await last.WaitForAsync();
		var edge = await last.EvaluateAsync<double[]>("""
			menu => {
				const rect = menu.getBoundingClientRect();
				return [rect.left, rect.right, menu.previousElementSibling.getBoundingClientRect().left, document.documentElement.clientWidth];
			}
			""");
		Assert.That(edge[1], Is.LessThanOrEqualTo(edge[3]), "The menu ends inside the window.");
		Assert.That(edge[0], Is.LessThan(edge[2]), "The menu was moved to the left of its button to fit.");
		Assert.That(edge[0], Is.Not.Negative);
		await lastButton.PressAsync("Escape");
		await last.WaitForAsync(new() { State = WaitForSelectorState.Detached });
		await commands.EvaluateAsync("strip => strip.style.justifyContent = ''");

		// Narrowing the window wraps the toolbar after one command and then another. At every width a drawn separator stands between
		// two commands of its row, and every row starts at the toolbar's edge.
		var trimmed = 0;
		var wrapped = false;
		for (var width = 1100; width >= 320; width -= 10) {
			await _page.SetViewportSizeAsync(width, 900);
			var layout = await _page.EvaluateAsync<double[]>("""
				() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(() => {
					const commands = document.querySelector('[role=toolbar][aria-label="Application toolbar"] .sphere10-tool-commands');
					const items = Array.from(commands.children, item => ({ separator: item.getAttribute('role') === 'separator',
						drawn: getComputedStyle(item).visibility !== 'hidden', rect: item.getBoundingClientRect() })).filter(entry => entry.rect.width || entry.rect.height);
					const rows = [];
					let bottom = 0;
					for (const entry of items) {
						if (!rows.length || entry.rect.top >= bottom - 1) {
							rows.push([]);
							bottom = entry.rect.bottom;
						}
						bottom = Math.max(bottom, entry.rect.bottom);
						rows[rows.length - 1].push(entry);
					}
					const start = commands.getBoundingClientRect().left;
					let edges = 0;
					let indent = 0;
					for (const row of rows) {
						const drawn = row.filter(entry => entry.drawn);
						if (!drawn.length)
							continue;
						if (drawn[0].separator || drawn[drawn.length - 1].separator)
							edges++;
						indent = Math.max(indent, Math.abs(drawn[0].rect.left - start));
					}
					resolve([rows.length, edges, indent, items.filter(entry => entry.separator && !entry.drawn).length]);
				})))
				""");
			Assert.That(layout[1], Is.Zero, $"At {width} pixels a separator is drawn at the start or end of a row.");
			Assert.That(layout[2], Is.LessThan(1.5), $"At {width} pixels a row does not start at the toolbar's edge.");
			wrapped |= layout[0] > 1;
			if (layout[3] > 0 && trimmed++ == 0)
				await AttachScreenshotAsync($"toolbar-trimmed-{width}");
		}
		Assert.That(wrapped, Is.True, "The sweep must wrap the toolbar.");
		Assert.That(trimmed, Is.GreaterThan(0), "The sweep must wrap the toolbar at a separator at least once.");
	}

	/// <summary>
	/// At medium widths the toolbar content kept its whole width, which left the commands a third of the row and wrapped them into
	/// three rows beside content on one line (owner, 28 December 2026). Whenever the commands wrap, the content has given way too,
	/// and the commands hold the larger part of a row they need more of.
	/// </summary>
	[Test]
	public async Task ToolbarCommandsAndContentShareARowThatIsTooNarrowForBoth() {
		await OpenPatternScreenAsync("Menus & commands", "[data-showcase=commands]");
		var wrapped = 0;
		for (var width = 1280; width >= 780; width -= 20) {
			await _page.SetViewportSizeAsync(width, 900);
			var layout = await _page.EvaluateAsync<double[]>("""
				() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(() => {
					const strip = document.querySelector('[role=toolbar][aria-label="Application toolbar"]');
					const commands = strip.querySelector('.sphere10-tool-commands');
					const content = strip.querySelector('.sphere10-tool-content');
					// A row ends where the next item starts below everything before it; items of one row differ in height.
					const rows = area => {
						let count = 0;
						let bottom = -Infinity;
						for (const rect of Array.from(area.children, item => item.getBoundingClientRect()).filter(rect => rect.width || rect.height)) {
							if (rect.top >= bottom - 1)
								count++;
							bottom = Math.max(bottom, rect.bottom);
						}
						return count;
					};
					const widths = [commands.getBoundingClientRect().width, content.getBoundingClientRect().width];
					// What each area needs on one line.
					const needs = [commands, content].map(area => {
						const previous = area.style.cssText;
						area.style.flex = '0 0 auto';
						area.style.flexWrap = 'nowrap';
						const need = area.getBoundingClientRect().width;
						area.style.cssText = previous;
						return need;
					});
					resolve([rows(commands), rows(content), widths[0], widths[1], needs[0], needs[1]]);
				})))
				""");
			if (layout[0] <= 1)
				continue;
			wrapped++;
			Assert.That(layout[3], Is.LessThan(layout[5] - 1),
				$"At {width} pixels the commands wrap into {layout[0]} rows ({layout[2]:0} of the {layout[4]:0} pixels they need) while the content keeps its whole width of {layout[5]:0} pixels.");
			if (layout[4] > layout[5])
				Assert.That(layout[2], Is.GreaterThan(layout[3]), $"At {width} pixels the commands need more of the row than the content and hold less of it.");
			if (wrapped == 1)
				await AttachScreenshotAsync($"toolbar-shared-{width}");
		}
		Assert.That(wrapped, Is.GreaterThan(0), "The sweep must wrap the toolbar's commands.");
	}

	private async Task OpenPatternScreenAsync(string title, string marker) {
		var sidebar = _page.GetByRole(AriaRole.Complementary, new() { Name = "Application navigation", Exact = true });
		if (!await sidebar.IsVisibleAsync())
			await _page.GetByRole(AriaRole.Button, new() { Name = "Menu", Exact = true }).ClickAsync();
		var block = _page.GetByRole(AriaRole.Navigation, new() { Name = "Application blocks", Exact = true })
			.GetByRole(AriaRole.Button, new() { Name = "Application patterns", Exact = true });
		if (await block.GetAttributeAsync("aria-current") != "page")
			await block.ClickAsync();
		if (!await sidebar.IsVisibleAsync())
			await _page.GetByRole(AriaRole.Button, new() { Name = "Menu", Exact = true }).ClickAsync();
		await sidebar.GetByRole(AriaRole.Button, new() { Name = title, Exact = true }).ClickAsync();
		await ActiveScreen.Locator(marker).WaitForAsync();
		var menuToggle = _page.GetByRole(AriaRole.Button, new() { Name = "Menu", Exact = true });
		if (await menuToggle.IsVisibleAsync() && await menuToggle.GetAttributeAsync("aria-expanded") == "true")
			await menuToggle.ClickAsync();
	}

	private async Task CloseDialogAsync() {
		var dialog = _page.Locator("#modern-modal");
		await dialog.Locator(".modal-footer").GetByRole(AriaRole.Button, new() { Name = "Close", Exact = true }).ClickAsync();
		await dialog.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
	}

	// A wizard step is exactly one group box whose legend names what it asks, with no heading of its own (wizard guideline).
	private static async Task WaitForWizardStepAsync(ILocator host, string caption) {
		await host.GetByRole(AriaRole.Group, new() { Name = caption, Exact = true }).WaitForAsync();
		var content = host.Locator(".wizard-content");
		Assert.That(await content.Locator("fieldset.sphere10-group-box").CountAsync(), Is.EqualTo(1), $"The {caption} step must be one group box.");
		Assert.That(await content.Locator("h1, h2, h3, h4, h5, h6").CountAsync(), Is.Zero, $"The {caption} step must have no heading of its own.");
	}

	private static async Task NextWizardStepAsync(ILocator host, string button, string caption) {
		await host.GetByRole(AriaRole.Button, new() { Name = button, Exact = true }).ClickAsync();
		await WaitForWizardStepAsync(host, caption);
	}

	private async Task WaitForFocusAsync(ILocator element) {
		await element.EvaluateAsync("element => element.setAttribute('data-await-focus', 'true')");
		await _page.WaitForFunctionAsync("() => document.activeElement?.getAttribute('data-await-focus') === 'true'");
		Assert.That(await element.EvaluateAsync<bool>("element => element === document.activeElement"), Is.True);
		await element.EvaluateAsync("element => element.removeAttribute('data-await-focus')");
	}

	private Task WaitForThemeAsync(string theme) => _page.WaitForFunctionAsync("""
		theme => {
			const provider = document.querySelector('[data-sphere10-theme]');
			const link = document.querySelector('link[data-sphere10-theme-stylesheet]');
			if (provider?.getAttribute('data-sphere10-theme') !== theme || link?.getAttribute('data-sphere10-theme-stylesheet') !== theme || !link.sheet || link.sheet.href !== link.href)
				return false;
			return Array.from(link.sheet.cssRules).some(rule => rule.type === CSSRule.STYLE_RULE && rule.selectorText.includes('[data-sphere10-theme=') && provider.matches(rule.selectorText));
		}
		""", theme);

	private async Task VerifyContainmentAsync() {
		var sizes = await _page.EvaluateAsync<double[]>("""
			() => {
				const body = document.querySelector('.sphere10-screen-body');
				return [document.documentElement.scrollWidth, document.documentElement.clientWidth, body.scrollWidth, body.clientWidth];
			}
			""");
		Assert.That(sizes[0], Is.LessThanOrEqualTo(sizes[1] + 1), "The showcase shell must stay inside the viewport.");
		Assert.That(sizes[2], Is.LessThanOrEqualTo(sizes[3] + 1), "Showcase content must fit its pane without horizontal page scrolling.");
	}

	private async Task AttachScreenshotAsync(string phase) {
		var directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "ShowcaseBrowserTests");
		Tools.FileSystem.CreateDirectory(directory);
		var path = Path.Combine(directory, $"{TestContext.CurrentContext.Test.ID}-{phase}.png");
		await _page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = true });
		TestContext.AddTestAttachment(path, phase);
	}
}
