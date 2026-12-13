// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Text.Json;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// Verifies the views of a database: the tab strip and title line, every layout, grouping, sources, widgets, and what a view shows
/// when its input is empty or incomplete. A database without views is verified to render as it did before views existed.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class DatabaseViewRenderingTests {

	/// <summary>The first day of the dated rows.</summary>
	private static readonly DateTimeOffset _firstDay = new(2026, 3, 2, 0, 0, 0, TimeSpan.Zero);

	#region Views

	/// <summary>Checks that a database without views renders as it did before, whatever else of the newer members it carries.</summary>
	/// <param name="environment">The environment rendered for.</param>
	[Test]
	public void ADatabaseWithoutViewsRendersAsBefore([Values] RenderEnvironment environment) {
		// The members that only views read change nothing about the one table.
		var plain = new DatabaseBlock {
			Metadata = new Metadata { SourceId = "database", Anchor = "database" },
			Columns = [new DatabaseColumn { Label = "Name" }, new DatabaseColumn { Label = "Done" }],
			Rows = [new DatabaseRow { Cells = [new TextValue { Text = [new TextInline { Text = "First" }] }, new BooleanValue { Boolean = true }] }]
		};
		var decorated = plain with {
			Title = "Titled",
			Icon = new Icon { Emoji = "⭐" },
			Sources = [new DatabaseSource { Key = "other" }],
			Rows = [plain.Rows[0] with { Key = "first", Title = "First", Url = "/first", CoverUrl = "https://example.test/cover.png" }]
		};
		var options = RendererTestData.CreateOptions() with { Environment = environment };
		var html = new HtmlRenderer().Render(new DocumentBlock { RenderFrame = false, Children = [decorated] }, options).Html;
		Assert.That(html, Is.EqualTo(new HtmlRenderer().Render(new DocumentBlock { RenderFrame = false, Children = [plain] }, options).Html));

		// It is the sortable table, with the block form of a checkbox and none of the markup of views.
		var parsed = new HtmlParser().ParseDocument(html);
		Assert.That(parsed.QuerySelectorAll("table.ln-database"), Has.Length.EqualTo(1));
		Assert.That(parsed.QuerySelector("table.ln-database").Attributes.Select(attribute => attribute.Name), Is.EqualTo(new[] { "class" }));
		Assert.That(parsed.QuerySelector("table.ln-database").ParentElement.Id, Is.EqualTo("database"));
		Assert.That(parsed.QuerySelectorAll("th, td").Select(cell => cell.Attributes.Length), Is.All.Zero);
		Assert.That(parsed.QuerySelector(".ln-database-views, .ln-database-checkbox, [data-ln-database-view]"), Is.Null);
	}

	/// <summary>Checks that several views are the tabs of one strip, each with a panel of its own, and that a widget is not among them.</summary>
	[Test]
	public void SeveralViewsAreTheTabsOfOneStrip() {
		var parsed = Render(CreateDatabase(
			new DatabaseView { Key = "list", Name = "As a list", Layout = DatabaseViewLayout.List },
			new DatabaseView { Key = "table", Name = "As a table", Layout = DatabaseViewLayout.Table },
			new DatabaseView { Key = "widget", Name = "Only on a dashboard", Layout = DatabaseViewLayout.List, IsWidget = true }
		));

		// The tabs controller finds the panels and their labels as children of the strip.
		var panels = parsed.QuerySelectorAll(".ln-database-views > [data-ln-tabs] > [data-ln-tab]");
		Assert.That(panels.Select(panel => panel.QuerySelector(":scope > [data-ln-tab-label]").TextContent), Is.EqualTo(new[] { "As a list", "As a table" }));
		Assert.That(panels.Select(panel => panel.Id), Is.EqualTo(new[] { "database-view-1", "database-view-2" }));
		Assert.That(panels.Select(panel => panel.GetAttribute("data-ln-view-key")), Is.EqualTo(new[] { "list", "table" }));
		Assert.That(panels[0].ClassList, Does.Contain("ln-database-view-list"));
		Assert.That(panels[1].ClassList, Does.Contain("ln-database-view-table"));
		Assert.That(parsed.Body.TextContent, Does.Not.Contain("Only on a dashboard"));

		// The strip has a class that no layout of a view shares, so the styles of the strip never reach a panel.
		Assert.That(parsed.QuerySelector(".ln-database-views > [data-ln-tabs]").ClassName, Is.EqualTo("ln-tabs ln-database-view-tabs"));
		Assert.That(parsed.QuerySelectorAll(".ln-database-view-tabs"), Has.Length.EqualTo(1));
	}

	/// <summary>Checks that the database of the documentation's example renders its three views as a snippet.</summary>
	[Test]
	public void TheDocumentedExampleRendersItsViews() {
		// The example is the one in the package README and the database views guide.
		var database = new DatabaseBlock {
			Title = "Projects",
			Columns = [
				new DatabaseColumn { Key = "name", Label = "Name", Type = "title", IsTitle = true },
				new DatabaseColumn { Key = "status", Label = "Status", Type = "status" },
				new DatabaseColumn { Key = "dates", Label = "Dates", Type = "date" }
			],
			Rows = [
				new DatabaseRow {
					Key = "bridge",
					Title = "Harbour bridge inspection",
					Url = "/projects/bridge",
					Cells = [
						new TextValue { Text = [new TextInline { Text = "Harbour bridge inspection" }] },
						new ChoiceValue { Choices = [new Choice { Label = "Done", Color = Color.Green }] },
						new DateValue { Date = new Date { Start = new DateTimeOffset(2026, 11, 6, 0, 0, 0, TimeSpan.Zero), IncludeTime = false } }
					]
				}
			],
			Views = [
				new DatabaseView { Key = "all", Name = "All projects", Layout = DatabaseViewLayout.Table },
				new DatabaseView {
					Key = "board",
					Name = "Board",
					Layout = DatabaseViewLayout.Board,
					Columns = [new DatabaseViewColumn { Key = "name" }, new DatabaseViewColumn { Key = "dates" }],
					Groups = [new DatabaseViewGroup { Label = "Done", Color = Color.Green, Rows = ["bridge"] }]
				},
				new DatabaseView { Key = "calendar", Name = "Calendar", Layout = DatabaseViewLayout.Calendar, DateColumn = "dates" }
			]
		};
		var parsed = new HtmlParser().ParseDocument(new HtmlRenderer().RenderSnippet(database, RendererTestData.CreateOptions()).Html);
		Assert.That(parsed.QuerySelectorAll("[data-ln-tab-label]").Select(label => label.TextContent), Is.EqualTo(new[] { "All projects", "Board", "Calendar" }));
		Assert.That(parsed.QuerySelector(".ln-database-board-column .ln-database-card-title a").GetAttribute("href"), Is.EqualTo("/projects/bridge"));
		Assert.That(ReadData(parsed.QuerySelector("[data-ln-database-live='calendar']")).GetProperty("events").GetArrayLength(), Is.EqualTo(1));
	}

	/// <summary>Checks that a single view has no tab strip, and shows its name only under the title of the database.</summary>
	/// <param name="hasTitle">Whether the database has a title.</param>
	[Test]
	public void ASingleViewHasNoStrip([Values] bool hasTitle) {
		var database = CreateDatabase(new DatabaseView { Key = "list", Name = "The only view", Layout = DatabaseViewLayout.List });
		var parsed = Render(hasTitle ? database : database with { Title = "", Icon = null });
		Assert.That(parsed.QuerySelector("[data-ln-tabs]"), Is.Null);
		Assert.That(parsed.QuerySelectorAll(".ln-database-view"), Has.Length.EqualTo(1));
		Assert.That(parsed.QuerySelector(".ln-database-title") != null, Is.EqualTo(hasTitle));
		Assert.That(parsed.QuerySelector(".ln-database-view-label")?.TextContent, Is.EqualTo(hasTitle ? "The only view" : null));
	}

	/// <summary>Checks that the title line shows the icon and the name of the database as text.</summary>
	[Test]
	public void TheTitleLineShowsTheIconAndTheName() {
		var parsed = Render(CreateDatabase(new DatabaseView { Layout = DatabaseViewLayout.List }) with { Title = "Tasks & <plans>" });
		Assert.That(parsed.QuerySelector(".ln-database-title-text").TextContent, Is.EqualTo("Tasks & <plans>"));
		Assert.That(parsed.QuerySelector(".ln-database-title").TextContent, Does.Contain("📋"));
	}

	/// <summary>Checks that a database whose views are all widgets, a view without rows and a view of rows that do not exist show the empty state.</summary>
	/// <param name="layout">The layout of the view.</param>
	[TestCase(DatabaseViewLayout.Table)]
	[TestCase(DatabaseViewLayout.List)]
	[TestCase(DatabaseViewLayout.Gallery)]
	[TestCase(DatabaseViewLayout.Board)]
	[TestCase(DatabaseViewLayout.Calendar)]
	[TestCase(DatabaseViewLayout.Timeline)]
	[TestCase(DatabaseViewLayout.Chart)]
	[TestCase(DatabaseViewLayout.Map)]
	[TestCase(DatabaseViewLayout.Dashboard)]
	public void AViewWithNothingToShowShowsTheEmptyState(DatabaseViewLayout layout) {
		// Rows that the database does not hold are skipped, which leaves none.
		var view = new DatabaseView { Layout = layout, Rows = ["missing"], DateColumn = "when", PlaceColumn = "where" };
		Assert.That(Render(CreateDatabase(view)).QuerySelectorAll(".ln-database-view-content > .ln-database-empty"), Has.Length.EqualTo(1));

		// So does a view of a database without rows.
		Assert.That(Render(CreateDatabase(view with { Rows = null }) with { Rows = [] }).QuerySelectorAll(".ln-database-empty"), Has.Length.EqualTo(1));
	}

	/// <summary>Checks that a database whose views are all widgets shows the empty state in place of a panel.</summary>
	[Test]
	public void ADatabaseOfWidgetsOnlyShowsTheEmptyState() {
		var parsed = Render(CreateDatabase(new DatabaseView { Layout = DatabaseViewLayout.List, IsWidget = true }));
		Assert.That(parsed.QuerySelector(".ln-database-view"), Is.Null);
		Assert.That(parsed.QuerySelectorAll(".ln-database-empty"), Has.Length.EqualTo(1));
	}

	/// <summary>Checks that every layout renders in both environments and modes with every token of its templates supplied.</summary>
	/// <param name="environment">The environment rendered for.</param>
	/// <param name="mode">The mode rendered in.</param>
	[Test]
	public void EveryLayoutRendersWithAllItsTokens([Values] RenderEnvironment environment, [Values] RenderMode mode) {
		// A token that the renderer does not supply stays in the page as it is written in the template.
		var html = new HtmlRenderer().Render(
			new DocumentBlock { RenderFrame = false, Children = [DatabaseViewTestData.CreateDatabase()] },
			RendererTestData.CreateOptions() with { Environment = environment, Mode = mode }
		).Html;
		Assert.That(html, Does.Not.Match(@"\{[A-Za-z_]{2,}\}"));

		// An identifier names one element, also where a dashboard shows a view a second time.
		var identifiers = new HtmlParser().ParseDocument(html).QuerySelectorAll("[id]").Select(element => element.Id).Where(id => id.Length > 0).ToArray();
		Assert.That(identifiers, Is.Unique);
	}

	/// <summary>Checks that the libraries that draw views are files the render emits, with their licences, and are named only by the views that need them.</summary>
	/// <param name="environment">The environment rendered for.</param>
	[Test]
	public void TheLibrariesOfViewsAreEmittedThemeFiles([Values] RenderEnvironment environment) {
		// A site that serves its own theme files loads nothing from anywhere else.
		var result = new HtmlRenderer().Render(
			new DocumentBlock { Title = "Views", Children = [DatabaseViewTestData.CreateDatabase()] },
			RendererTestData.CreateOptions() with { Environment = environment, ThemeHosting = ThemeHosting.Local }
		);
		var parsed = new HtmlParser().ParseDocument(result.Html);
		var emitted = result.Assets.Select(asset => "/render-assets/" + asset.RelativePath).ToArray();
		var required = parsed.QuerySelectorAll("[data-ln-require-script], [data-ln-require-style]")
			.SelectMany(view => new[] { view.GetAttribute("data-ln-require-script"), view.GetAttribute("data-ln-require-style") })
			.Where(url => url != null)
			.Distinct()
			.ToArray();
		Assert.That(required, Is.SubsetOf(emitted));

		// The page loads none of them itself: the script of the theme does, when a view asks.
		var loaded = parsed.QuerySelectorAll("script[src], link[href]").Select(element => element.GetAttribute("src") ?? element.GetAttribute("href"));
		Assert.That(loaded.Intersect(required), Is.Empty);
		foreach (var library in new[] { "fullcalendar/index.global.min.js", "frappe-gantt/frappe-gantt.umd.js", "chartjs/chart.umd.min.js" })
			Assert.That(required.Count(url => url.EndsWith("/resources/" + library, StringComparison.Ordinal)), Is.EqualTo(1), library);

		// Only an online page draws a map. The licence of each library travels with its files.
		Assert.That(
			required.Count(url => url.EndsWith("/resources/leaflet/leaflet.js", StringComparison.Ordinal)),
			Is.EqualTo(environment == RenderEnvironment.Online ? 1 : 0)
		);
		foreach (var licence in new[] { "fullcalendar/LICENSE.md", "frappe-gantt/license.txt", "chartjs/LICENSE.md", "leaflet/LICENSE" })
			Assert.That(emitted.Count(url => url.EndsWith("/resources/" + licence, StringComparison.Ordinal)), Is.EqualTo(1), licence);
	}

	/// <summary>Checks that a row without a key is shown by a view of every row, and by no view that names its rows.</summary>
	[Test]
	public void ARowWithoutAKeyIsShownOnlyByAViewOfEveryRow() {
		var database = CreateDatabase(new DatabaseView { Layout = DatabaseViewLayout.List });
		database = database with { Rows = [
			.. database.Rows,
			new DatabaseRow { Title = "Unkeyed" },
			new DatabaseRow { Key = "a", Title = "A second row with the key of the first" }
		] };
		Assert.That(Render(database).QuerySelectorAll(".ln-database-list-item"), Has.Length.EqualTo(6));

		// A key names the first row that has it, and an empty key names none.
		var named = Render(database with { Views = [new DatabaseView { Layout = DatabaseViewLayout.List, Rows = ["a", "", "c"] }] });
		Assert.That(named.QuerySelectorAll(".ln-database-list-title a").Select(title => title.TextContent.Trim()), Is.EqualTo(new[] { "Alpha", "Gamma" }));
	}

	/// <summary>Checks that a view of another source shows the columns and rows of that source, and a view of a source that is missing shows nothing.</summary>
	[Test]
	public void AViewShowsTheRowsOfItsSource() {
		var database = CreateDatabase(
			new DatabaseView { Key = "people", Name = "People", Layout = DatabaseViewLayout.Table, Source = "people" },
			new DatabaseView { Key = "lost", Name = "Lost", Layout = DatabaseViewLayout.Table, Source = "nowhere" }
		) with {
			Sources = [
				new DatabaseSource {
					Key = "people",
					Columns = [new DatabaseColumn { Key = "person", Label = "Person", Type = "title", IsTitle = true }],
					Rows = [new DatabaseRow { Key = "p1", Title = "Ada", Cells = [new TextValue { Text = [new TextInline { Text = "Ada" }] }] }]
				}
			]
		};
		var panels = Render(database).QuerySelectorAll(".ln-database-view");
		Assert.That(panels[0].QuerySelectorAll("thead th").Select(cell => cell.TextContent.Trim()), Is.EqualTo(new[] { "Person" }));
		Assert.That(panels[0].QuerySelectorAll("tbody td").Select(cell => cell.TextContent.Trim()), Is.EqualTo(new[] { "Ada" }));
		Assert.That(panels[1].QuerySelector(".ln-database-empty"), Is.Not.Null);
	}

	#endregion

	#region Table and list

	/// <summary>Checks that a table view shows the columns of the view in its order, and leaves out a column the database does not have.</summary>
	[Test]
	public void ATableViewShowsItsColumnsInOrder() {
		var view = new DatabaseView { Layout = DatabaseViewLayout.Table, Columns = [new() { Key = "status" }, new() { Key = "unknown" }, new() { Key = "name" }] };
		var parsed = Render(CreateDatabase(view));
		Assert.That(parsed.QuerySelectorAll("thead th").Select(cell => cell.TextContent.Trim()), Is.EqualTo(new[] { "Status", "Name" }));
		Assert.That(parsed.QuerySelectorAll("tbody tr").First().QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()), Is.EqualTo(new[] { "Open", "Alpha" }));

		// Without groups it is the sortable table of a database, under an identifier of its own inside the view.
		Assert.That(parsed.QuerySelector("#database-view-1 table.ln-database[data-ln-database-view]").ParentElement.Id, Is.EqualTo("database-view-1-table"));
		Assert.That(parsed.QuerySelectorAll("tbody tr"), Has.Length.EqualTo(4));
	}

	/// <summary>Checks that a column of a table view has its authored width, and that a column without one is left to the table.</summary>
	[Test]
	public void ATableViewHonoursTheWidthsOfItsColumns() {
		var view = new DatabaseView {
			Layout = DatabaseViewLayout.Table,
			Columns = [new() { Key = "name", Width = 240 }, new() { Key = "status" }, new() { Key = "notes", Width = 300, Wrap = true }]
		};
		var parsed = Render(CreateDatabase(view));

		// The heading fixes the width, and the cells below cut their text off there unless the column wraps.
		Assert.That(
			parsed.QuerySelectorAll("thead th").Select(cell => cell.GetAttribute("style")),
			Is.EqualTo(new[] { "width:240px;min-width:240px", null, "width:300px;min-width:300px" })
		);
		var cells = parsed.QuerySelector("tbody tr").QuerySelectorAll("td");
		Assert.That(cells.Select(cell => cell.GetAttribute("style")), Is.EqualTo(new[] { "max-width:240px", null, "max-width:300px" }));
		Assert.That(cells.Select(cell => cell.HasAttribute("data-ln-wrap")), Is.EqualTo(new[] { false, false, true }));
		Assert.That(parsed.QuerySelector("table").HasAttribute("data-ln-nowrap"), Is.True);

		// A view that wraps its cells does not cut them off, and one without widths has no styles at all.
		var unsized = Render(CreateDatabase(new DatabaseView { Layout = DatabaseViewLayout.Table, WrapCells = true }));
		Assert.That(unsized.QuerySelector("table").HasAttribute("data-ln-nowrap"), Is.False);
		Assert.That(unsized.QuerySelectorAll("th[style], td[style]"), Is.Empty);
	}

	/// <summary>Checks that a grouped table is one table with a section for each group, headed by the label, colour and count of the group.</summary>
	[Test]
	public void AGroupedTableHasASectionForEachGroup() {
		var view = new DatabaseView {
			Layout = DatabaseViewLayout.Table,
			Groups = CreateGroups(),
			Columns = [new() { Key = "name", Width = 200 }, new() { Key = "status" }]
		};
		var parsed = Render(CreateDatabase(view));
		var sections = parsed.QuerySelectorAll("table.ln-database-table > tbody.ln-database-table-group");
		Assert.That(sections, Has.Length.EqualTo(2));
		Assert.That(parsed.QuerySelector("table.ln-database"), Is.Null);

		// The heading spans the columns. A row that the database does not hold is skipped, and so is not counted.
		var heading = sections[0].QuerySelector("tr.ln-database-group-row > th");
		Assert.That(heading.GetAttribute("colspan"), Is.EqualTo("2"));
		Assert.That(heading.QuerySelector(".badge").TextContent, Is.EqualTo("Open"));
		Assert.That(heading.QuerySelector(".badge").ClassList, Does.Contain("ln-color-blue-background"));
		Assert.That(heading.QuerySelector(".ln-database-group-count").TextContent, Is.EqualTo("3"));
		Assert.That(sections.Select(section => section.QuerySelectorAll("tr:not(.ln-database-group-row)").Length), Is.EqualTo(new[] { 3, 1 }));
		Assert.That(parsed.QuerySelector("thead th").GetAttribute("style"), Is.EqualTo("width:200px;min-width:200px"));
	}

	/// <summary>Checks that a list view has a line for each row: its icon and linked title, then the values it has in the other columns.</summary>
	[Test]
	public void AListViewHasALineForEachRow() {
		var view = new DatabaseView { Layout = DatabaseViewLayout.List, Columns = [new() { Key = "name" }, new() { Key = "status" }, new() { Key = "notes" }] };
		var items = Render(CreateDatabase(view)).QuerySelectorAll(".ln-database-list > .ln-database-list-item");
		Assert.That(items, Has.Length.EqualTo(4));
		Assert.That(items[0].QuerySelector(".ln-database-list-title a").GetAttribute("href"), Is.EqualTo("/rows/a"));
		Assert.That(items[0].QuerySelector(".ln-database-list-title").TextContent, Does.Contain("🅰️").And.Contain("Alpha"));

		// The title is not repeated among the properties, and a value that is empty is left out.
		Assert.That(items[0].QuerySelectorAll(".ln-database-property").Select(property => property.GetAttribute("title")), Is.EqualTo(new[] { "Status", "Notes" }));
		Assert.That(items[1].QuerySelectorAll(".ln-database-property").Select(property => property.GetAttribute("title")), Is.EqualTo(new[] { "Status" }));

		// A row without a page is not a link, and one without a title still has a line.
		Assert.That(items[3].QuerySelector(".ln-database-list-title a"), Is.Null);
		Assert.That(items[3].QuerySelector(".ln-database-list-title").TextContent, Is.EqualTo("Untitled"));
	}

	/// <summary>Checks that a grouped list, gallery or timeline puts the rows of each group under its heading.</summary>
	/// <param name="layout">The layout of the view.</param>
	[TestCase(DatabaseViewLayout.List)]
	[TestCase(DatabaseViewLayout.Gallery)]
	public void AGroupedViewPutsItsRowsUnderHeadings(DatabaseViewLayout layout) {
		var groups = Render(CreateDatabase(new DatabaseView { Layout = layout, Groups = CreateGroups() })).QuerySelectorAll(".ln-database-group");
		Assert.That(groups.Select(group => group.QuerySelector(".ln-database-group-heading > .badge").TextContent), Is.EqualTo(new[] { "Open", "Closed" }));
		Assert.That(groups.Select(group => group.QuerySelector(".ln-database-group-count").TextContent), Is.EqualTo(new[] { "3", "1" }));
		Assert.That(groups.Select(group => group.QuerySelectorAll(".ln-database-list-item, .ln-database-card").Length), Is.EqualTo(new[] { 3, 1 }));
	}

	#endregion

	#region Cards

	/// <summary>Checks that a card takes its cover from where the view says, and has none when the row has no such image.</summary>
	/// <param name="cover">The source of the cover.</param>
	/// <param name="expected">The address of the cover of the first row, or null when it has none.</param>
	[TestCase(DatabaseCardCover.None, null)]
	[TestCase(DatabaseCardCover.PageCover, "https://example.test/cover-a.png")]
	[TestCase(DatabaseCardCover.PageContent, "https://example.test/content-a.png")]
	[TestCase(DatabaseCardCover.Column, "https://example.test/file-a.png")]
	public void ACardTakesItsCoverFromTheSourceOfTheView(DatabaseCardCover cover, string expected) {
		var view = new DatabaseView { Layout = DatabaseViewLayout.Gallery, Card = new DatabaseCard { Cover = cover, CoverColumn = "files" } };
		var cards = Render(CreateDatabase(view)).QuerySelectorAll(".ln-database-gallery > .ln-database-card");
		Assert.That(cards, Has.Length.EqualTo(4));
		Assert.That(cards[0].QuerySelector(".ln-database-card-cover > img")?.GetAttribute("src"), Is.EqualTo(expected));

		// The second row has no images at all, and the first file of the third is not an image.
		Assert.That(cards[1].QuerySelector(".ln-database-card-cover"), Is.Null);
		Assert.That(cards[2].QuerySelector(".ln-database-card-cover") != null, Is.EqualTo(cover == DatabaseCardCover.Column));
	}

	/// <summary>Checks that a card has the size, density and cover fit of the view, the linked title of its row and its properties.</summary>
	[Test]
	public void ACardHasTheShapeOfTheView() {
		var view = new DatabaseView {
			Layout = DatabaseViewLayout.Gallery,
			Columns = [new() { Key = "name" }, new() { Key = "status" }],
			Card = new DatabaseCard { Cover = DatabaseCardCover.PageCover, Size = DatabaseCardSize.Large, FitCover = true, Compact = true }
		};
		var parsed = Render(CreateDatabase(view));
		Assert.That(parsed.QuerySelector(".ln-database-gallery").ClassList, Does.Contain("ln-database-gallery-large"));
		var card = parsed.QuerySelector(".ln-database-card");
		Assert.That(card.ClassList, Does.Contain("ln-database-card-large").And.Contain("ln-database-card-compact"));
		Assert.That(card.QuerySelector(".ln-database-card-cover").ClassList, Does.Contain("ln-database-card-cover-contain"));
		Assert.That(card.QuerySelector(".ln-database-card-title a").GetAttribute("href"), Is.EqualTo("/rows/a"));
		Assert.That(card.QuerySelectorAll(".ln-database-property").Select(property => property.TextContent.Trim()), Is.EqualTo(new[] { "Open" }));

		// A view that says nothing about its cards has medium, comfortable cards without covers.
		var plain = Render(CreateDatabase(new DatabaseView { Layout = DatabaseViewLayout.Gallery })).QuerySelector(".ln-database-card");
		Assert.That(plain.ClassList, Does.Contain("ln-database-card-medium").And.Contain("ln-database-card-comfortable"));
		Assert.That(plain.QuerySelector(".ln-database-card-cover"), Is.Null);
	}

	/// <summary>Checks that the cover of a page keeps the part its author chose in view on a card, and that any other cover is left to the theme.</summary>
	[Test]
	public void ACardKeepsThePositionOfItsPageCover([Values(DatabaseCardCover.PageCover, DatabaseCardCover.PageContent)] DatabaseCardCover cover) {
		// The first row says which part of its cover shows, and the third has a cover without a position.
		var database = CreateDatabase(new DatabaseView { Layout = DatabaseViewLayout.Gallery, Card = new DatabaseCard { Cover = cover } });
		database = database with {
			Rows = database.Rows.Select(row => row.Key switch {
				"a" => row with { CoverPosition = 0.2 },
				"c" => row with { CoverUrl = "https://example.test/cover-c.png", ContentImageUrl = "https://example.test/content-c.png" },
				_ => row
			}).ToArray()
		};
		var images = Render(database).QuerySelectorAll(".ln-database-card-cover img");
		Assert.That(images, Has.Length.EqualTo(2));
		Assert.That(images[0].GetAttribute("style"), Is.EqualTo(cover == DatabaseCardCover.PageCover ? "object-position:50% 20%" : null));
		Assert.That(images[1].HasAttribute("style"), Is.False);
	}

	/// <summary>Checks that a number shows as its source writes it, and plainly without such a text.</summary>
	[Test]
	public void ANumberShowsAsItsSourceWritesIt() {
		var database = CreateDatabase(new DatabaseView { Layout = DatabaseViewLayout.Table, Columns = [new() { Key = "name" }, new() { Key = "amount" }] });
		var plain = Render(database).QuerySelectorAll("tbody tr")[0].LastElementChild.TextContent.Trim();
		database = database with {
			Rows = database.Rows.Select(row => row.Key == "a" ? row with { Cells = row.Cells.Select(cell => cell is NumberValue number ? number with { Text = "$10.00 <b>" } : cell).ToArray() } : row).ToArray()
		};
		var written = Render(database).QuerySelectorAll("tbody tr")[0].LastElementChild;
		Assert.That(plain, Is.EqualTo("10"));
		Assert.That(written.TextContent.Trim(), Is.EqualTo("$10.00 <b>"));
		Assert.That(written.QuerySelector("b"), Is.Null);
	}

	/// <summary>Checks that a board has a column of cards for each group, headed by its label, colour and count.</summary>
	[Test]
	public void ABoardHasAColumnForEachGroup() {
		var view = new DatabaseView { Layout = DatabaseViewLayout.Board, Groups = CreateGroups(), Card = new DatabaseCard { Cover = DatabaseCardCover.PageCover } };
		var columns = Render(CreateDatabase(view)).QuerySelectorAll(".ln-database-board > .ln-database-board-column");
		Assert.That(columns.Select(column => column.QuerySelector(".ln-database-group-heading > .badge").TextContent), Is.EqualTo(new[] { "Open", "Closed" }));
		Assert.That(columns[1].QuerySelector(".badge").ClassList, Does.Contain("ln-color-green-background"));
		Assert.That(columns.Select(column => column.QuerySelector(".ln-database-group-count").TextContent), Is.EqualTo(new[] { "3", "1" }));
		Assert.That(columns.Select(column => column.QuerySelectorAll(".ln-database-board-cards > .ln-database-card").Length), Is.EqualTo(new[] { 3, 1 }));
		Assert.That(columns[0].QuerySelector(".ln-database-card-cover > img").GetAttribute("src"), Is.EqualTo("https://example.test/cover-a.png"));

		// A board without groups has no columns to make, and shows its cards as a gallery.
		var ungrouped = Render(CreateDatabase(view with { Groups = [] }));
		Assert.That(ungrouped.QuerySelector(".ln-database-board"), Is.Null);
		Assert.That(ungrouped.QuerySelectorAll(".ln-database-gallery > .ln-database-card"), Has.Length.EqualTo(4));
	}

	/// <summary>Checks that each kind of value has a form that fits a card: small, inline and without the wrappers of a page block.</summary>
	[Test]
	public void EveryKindOfValueFitsACard() {
		// One row holds a value of every kind.
		var columns = new[] {
			"title",
			"check",
			"unchecked",
			"people",
			"files",
			"choice",
			"date",
			"number",
			"link",
			"reference",
			"computed",
			"compound",
			"place",
			"unknown"
		};
		var database = new DatabaseBlock {
			Columns = columns.Select(name => new DatabaseColumn { Key = name, Label = name, Type = name == "title" ? "title" : "text" }).ToArray(),
			Rows = [
				new DatabaseRow {
					Key = "row",
					Title = "Row",
					Cells = [
						new TextValue { Text = [new TextInline { Text = "Row" }] },
						new BooleanValue { Boolean = true },
						new BooleanValue { Boolean = false },
						new PeopleValue { People = [new Person { Name = "Ada" }, new Person { Name = "Grace" }] },
						new FilesValue {
							Files = [
								new MediaBlock { Type = MediaType.Image, Url = "https://example.test/photo.png", AltText = "A photo" },
								new MediaBlock { Type = MediaType.Pdf, Url = "https://example.test/brief.pdf", FileName = "brief.pdf" }
							]
						},
						new ChoiceValue { Choices = [new Choice { Label = "Urgent", Color = Color.Red }] },
						new DateValue { Date = new Date { Start = _firstDay, End = _firstDay.AddDays(2), IncludeTime = false } },
						new NumberValue { Number = 12.5 },
						new LinkValue { Url = "mailto:ada@example.test", Label = "ada@example.test" },
						new ReferenceValue { References = [
							new Reference { Label = "First page", Url = "/first" },
							new Reference { Label = "Second page", Url = "/second" }
						] },
						new ComputedValue { Value = new NumberValue { Number = 7 } },
						new CompoundValue { Values = [
							new TextValue { Text = [new TextInline { Text = "One" }] },
							new EmptyValue(),
							new TextValue { Text = [new TextInline { Text = "Two" }] }
						] },
						new PlaceValue { Name = "Town hall", Address = "1 Main Street", Latitude = -33.87, Longitude = 151.21 },
						new UnsupportedValue { Text = "Shown text", Diagnostic = "{\"kind\":\"unknown\"}" }
					]
				}
			],
			Views = [new DatabaseView { Layout = DatabaseViewLayout.Gallery }]
		};
		var card = Render(database).QuerySelector(".ln-database-card");
		IElement Find(string name) => card.QuerySelector($".ln-database-property[title='{name}']");

		// A checkbox is the control alone, and people and references are a run of text.
		Assert.That(Find("check").QuerySelector("input.ln-database-checkbox[type=checkbox][disabled]").HasAttribute("checked"), Is.True);
		Assert.That(Find("unchecked").QuerySelector("input.ln-database-checkbox").HasAttribute("checked"), Is.False);
		Assert.That(card.QuerySelector(".form-check, figure, p"), Is.Null);
		Assert.That(Find("people").TextContent, Does.Contain("Ada").And.Contain(", ").And.Contain("Grace"));
		Assert.That(Find("reference").QuerySelectorAll("a").Select(link => link.GetAttribute("href")), Is.EqualTo(new[] { "/first", "/second" }));

		// An image is a thumbnail that opens the image, and any other file is a link by its name.
		Assert.That(Find("files").QuerySelector("a.ln-database-thumbnail > img").GetAttribute("src"), Is.EqualTo("https://example.test/photo.png"));
		Assert.That(Find("files").QuerySelector("a.ln-database-thumbnail > img").GetAttribute("alt"), Is.EqualTo("A photo"));
		Assert.That(Find("files").QuerySelector("a.ln-database-file").TextContent, Is.EqualTo("brief.pdf"));
		Assert.That(Find("files").QuerySelector("a.ln-database-file").GetAttribute("href"), Is.EqualTo("https://example.test/brief.pdf"));

		// The other kinds keep their inline forms.
		Assert.That(Find("choice").QuerySelector(".badge").TextContent, Is.EqualTo("Urgent"));
		Assert.That(Find("date").TextContent, Does.Contain("March 2, 2026").And.Contain("March 4, 2026"));
		Assert.That(Find("number").TextContent.Trim(), Is.EqualTo("12.5"));
		Assert.That(Find("link").QuerySelector("a").GetAttribute("href"), Is.EqualTo("mailto:ada@example.test"));
		Assert.That(Find("computed").TextContent.Trim(), Is.EqualTo("7"));
		Assert.That(Find("compound").TextContent, Does.Contain("One").And.Contain("Two"));
		Assert.That(Find("place").QuerySelector(".ln-place-name").TextContent, Is.EqualTo("Town hall"));
		Assert.That(Find("place").QuerySelector(".ln-place-address").TextContent, Is.EqualTo("1 Main Street"));
		Assert.That(Find("place").QuerySelector(".ln-place").GetAttribute("data-ln-latitude"), Is.EqualTo("-33.87"));

		// A value of an unknown kind shows its text, and keeps its diagnostic out of sight.
		Assert.That(Find("unknown").QuerySelector(".ln-unsupported-text").TextContent, Is.EqualTo("Shown text"));
		Assert.That(Find("unknown").QuerySelector(".ln-unsupported-diagnostic").HasAttribute("hidden"), Is.True);
	}

	#endregion

	#region Calendar, timeline and map

	/// <summary>Checks that a calendar carries its dated rows as data, names its library through the theme, and keeps a readable list.</summary>
	/// <param name="week">Whether the view shows a week.</param>
	[Test]
	public void ACalendarCarriesItsEventsAsData([Values] bool week) {
		var view = new DatabaseView { Layout = DatabaseViewLayout.Calendar, DateColumn = "when", WeekCalendar = week, ShowWeekends = !week };
		var parsed = Render(CreateDatabase(view));
		var calendar = parsed.QuerySelector("[data-ln-database-live='calendar']");

		// The library is a file of the theme, loaded only where a calendar is.
		Assert.That(calendar.GetAttribute("data-ln-require-script"), Does.StartWith("/render-assets/").And.EndWith("/resources/fullcalendar/index.global.min.js"));
		Assert.That(parsed.QuerySelectorAll("script[src]").Select(script => script.GetAttribute("src")), Has.None.Contain("fullcalendar"));

		// The row without a date is left out. A whole-day event ends the day after its last day, as calendars count.
		var data = ReadData(calendar);
		Assert.That(data.GetProperty("week").GetBoolean(), Is.EqualTo(week));
		Assert.That(data.GetProperty("weekends").GetBoolean(), Is.EqualTo(!week));
		var events = data.GetProperty("events").EnumerateArray().ToArray();
		Assert.That(events.Select(item => item.GetProperty("title").GetString()), Is.EqualTo(new[] { "Alpha", "Beta </script><script>alert(1)</script>", "Gamma" }));
		Assert.That(events[0].GetProperty("start").GetString(), Is.EqualTo("2026-03-02"));
		Assert.That(events[0].GetProperty("end").GetString(), Is.EqualTo("2026-03-05"));
		Assert.That(events[0].GetProperty("allDay").GetBoolean(), Is.True);
		Assert.That(events[0].GetProperty("url").GetString(), Is.EqualTo("/rows/a"));
		Assert.That(events[1].GetProperty("end").ValueKind, Is.EqualTo(JsonValueKind.Null));
		Assert.That(events[2].GetProperty("start").GetString(), Is.EqualTo("2026-03-09T14:30:00+00:00"));
		Assert.That(events[2].GetProperty("allDay").GetBoolean(), Is.False);

		// A page without scripts shows the same rows as a list, each led by its date.
		var items = calendar.QuerySelectorAll(".ln-database-fallback .ln-database-list-item");
		Assert.That(items, Has.Length.EqualTo(3));
		Assert.That(items[0].FirstElementChild.ClassList, Does.Contain("ln-database-property"));
		Assert.That(items[0].FirstElementChild.TextContent, Does.Contain("March 2, 2026"));
	}

	/// <summary>Checks that the text of a row cannot end the data of a view and start a script of its own.</summary>
	[Test]
	public void TheDataOfAViewIsNeverExecutableScript() {
		var html = new HtmlRenderer().Render(
			new DocumentBlock { RenderFrame = false, Children = [CreateDatabase(new DatabaseView { Layout = DatabaseViewLayout.Calendar, DateColumn = "when" })] },
			RendererTestData.CreateOptions()
		).Html;
		var scripts = new HtmlParser().ParseDocument(html).QuerySelectorAll("script");
		Assert.That(scripts.Select(script => script.GetAttribute("type")), Is.EqualTo(new[] { "application/json" }));
		Assert.That(scripts[0].TextContent, Does.Not.Contain("<"));
	}

	/// <summary>Checks that a calendar, timeline or map whose column is missing, or that no row has a value for, is a list of its rows.</summary>
	/// <param name="layout">The layout of the view.</param>
	/// <param name="column">The column the view names.</param>
	[TestCase(DatabaseViewLayout.Calendar, null)]
	[TestCase(DatabaseViewLayout.Calendar, "missing")]
	[TestCase(DatabaseViewLayout.Calendar, "status")]
	[TestCase(DatabaseViewLayout.Timeline, null)]
	[TestCase(DatabaseViewLayout.Timeline, "name")]
	[TestCase(DatabaseViewLayout.Map, null)]
	[TestCase(DatabaseViewLayout.Map, "when")]
	public void AViewWithoutItsColumnIsAList(DatabaseViewLayout layout, string column) {
		var parsed = Render(CreateDatabase(new DatabaseView { Layout = layout, DateColumn = column, PlaceColumn = column }), RenderEnvironment.Online);
		Assert.That(parsed.QuerySelector("[data-ln-database-live]"), Is.Null);
		Assert.That(parsed.QuerySelectorAll(".ln-database-view-content > .ln-database-list > .ln-database-list-item"), Has.Length.EqualTo(4));
	}

	/// <summary>Checks that a timeline carries a bar for each dated row, from its start to the end of its range, with the scale of the view.</summary>
	/// <param name="scale">The scale of the view.</param>
	[Test]
	public void ATimelineCarriesItsBarsAsData(
		[Values(DatabaseTimelineScale.Hours, DatabaseTimelineScale.Week, DatabaseTimelineScale.Quarter)] DatabaseTimelineScale scale
	) {
		var view = new DatabaseView { Layout = DatabaseViewLayout.Timeline, DateColumn = "when", TimelineScale = scale };
		var timeline = Render(CreateDatabase(view)).QuerySelector("[data-ln-database-live='timeline']");
		Assert.That(timeline.GetAttribute("data-ln-require-script"), Does.EndWith("/resources/frappe-gantt/frappe-gantt.umd.js"));
		Assert.That(timeline.GetAttribute("data-ln-require-style"), Does.EndWith("/resources/frappe-gantt/frappe-gantt.css"));

		// Only a scale of hours takes the time of day. A date without an end is a bar of that day.
		var data = ReadData(timeline);
		var timed = scale == DatabaseTimelineScale.Hours;
		Assert.That(data.GetProperty("scale").GetString(), Is.EqualTo(scale.ToString().ToLowerInvariant()));
		Assert.That(data.GetProperty("timed").GetBoolean(), Is.EqualTo(timed));
		var tasks = data.GetProperty("tasks").EnumerateArray().ToArray();
		Assert.That(tasks.Select(task => task.GetProperty("name").GetString()), Is.EqualTo(new[] { "Alpha", "Beta </script><script>alert(1)</script>", "Gamma" }));
		Assert.That(tasks[0].GetProperty("start").GetString(), Is.EqualTo(timed ? "2026-03-02T00:00:00+00:00" : "2026-03-02"));
		Assert.That(tasks[0].GetProperty("end").GetString(), Is.EqualTo(timed ? "2026-03-04T00:00:00+00:00" : "2026-03-04"));
		Assert.That(tasks[1].GetProperty("end").GetString(), Is.EqualTo(tasks[1].GetProperty("start").GetString()));
		Assert.That(tasks[0].GetProperty("group").ValueKind, Is.EqualTo(JsonValueKind.Null));

		// Without groups there is no legend, and the readable form is one list.
		Assert.That(timeline.QuerySelector(".ln-database-legend").ChildElementCount, Is.Zero);
		Assert.That(timeline.QuerySelectorAll(".ln-database-fallback > .ln-database-list > .ln-database-list-item"), Has.Length.EqualTo(3));
	}

	/// <summary>Checks that a timeline with an end column ends each bar there, and that its groups colour the bars and head the readable list.</summary>
	[Test]
	public void ATimelineEndsItsBarsAtTheEndColumnAndGroupsThem() {
		var view = new DatabaseView { Layout = DatabaseViewLayout.Timeline, DateColumn = "when", EndDateColumn = "until", Groups = CreateGroups() };
		var timeline = Render(CreateDatabase(view)).QuerySelector("[data-ln-database-live='timeline']");
		var tasks = ReadData(timeline).GetProperty("tasks").EnumerateArray().ToArray();

		// The end column wins over the end of the range. An end before the start leaves a bar of the start day.
		Assert.That(tasks.Select(task => task.GetProperty("name").GetString()), Is.EqualTo(new[] { "Alpha", "Beta </script><script>alert(1)</script>", "Gamma" }));
		Assert.That(tasks[0].GetProperty("end").GetString(), Is.EqualTo("2026-03-20"));
		Assert.That(tasks[1].GetProperty("end").GetString(), Is.EqualTo("2026-03-05"));
		Assert.That(tasks.Select(task => task.GetProperty("group").GetString()), Is.EqualTo(new[] { "Open", "Open", "Closed" }));
		Assert.That(tasks.Select(task => task.GetProperty("color").GetString()), Is.EqualTo(new[] { "blue", "blue", "green" }));

		// The groups are the legend of the chart and the sections of the list. The undated row of the first group is in neither.
		Assert.That(timeline.QuerySelectorAll(".ln-database-legend > .badge").Select(badge => badge.TextContent), Is.EqualTo(new[] { "Open", "Closed" }));
		Assert.That(
			timeline.QuerySelectorAll(".ln-database-fallback > .ln-database-group").Select(group => group.QuerySelectorAll(".ln-database-list-item").Length),
			Is.EqualTo(new[] { 2, 1 })
		);
	}

	/// <summary>Checks that an online map carries the places that have coordinates as data, and lists every place for a reader without the map.</summary>
	[Test]
	public void AnOnlineMapCarriesItsPlacesAsData() {
		var view = new DatabaseView { Layout = DatabaseViewLayout.Map, PlaceColumn = "where" };
		var map = Render(CreateDatabase(view), RenderEnvironment.Online).QuerySelector("[data-ln-database-live='map']");
		Assert.That(map.GetAttribute("data-ln-require-script"), Does.EndWith("/resources/leaflet/leaflet.js"));
		Assert.That(map.GetAttribute("data-ln-require-style"), Does.EndWith("/resources/leaflet/leaflet.css"));
		Assert.That(map.GetAttribute("data-ln-map-tiles"), Does.Contain("{z}/{x}/{y}"));
		Assert.That(map.GetAttribute("data-ln-map-attribution"), Does.Contain("OpenStreetMap"));

		// A place without coordinates has no marker, because nothing looks its address up. It is still in the list.
		var places = ReadData(map).GetProperty("places").EnumerateArray().ToArray();
		Assert.That(places.Select(place => place.GetProperty("title").GetString()), Is.EqualTo(new[] { "Alpha" }));
		Assert.That(places[0].GetProperty("latitude").GetDouble(), Is.EqualTo(-33.86));
		Assert.That(places[0].GetProperty("longitude").GetDouble(), Is.EqualTo(151.21));
		Assert.That(places[0].GetProperty("name").GetString(), Is.EqualTo("Quay"));
		Assert.That(map.QuerySelectorAll(".ln-database-places .ln-database-list-item"), Has.Length.EqualTo(2));
		Assert.That(map.QuerySelector(".ln-database-places .ln-database-list-item").FirstElementChild.QuerySelector(".ln-place-name").TextContent, Is.EqualTo("Quay"));
	}

	/// <summary>Checks that an offline map is the list of its places, with nothing that reaches for the web.</summary>
	[Test]
	public void AnOfflineMapIsAListOfPlaces() {
		var view = new DatabaseView { Layout = DatabaseViewLayout.Map, PlaceColumn = "where" };
		var parsed = Render(CreateDatabase(view));
		Assert.That(parsed.QuerySelector("[data-ln-database-live], [data-ln-require-script], script"), Is.Null);
		Assert.That(parsed.QuerySelectorAll(".ln-database-map > .ln-database-places .ln-database-list-item"), Has.Length.EqualTo(2));
		Assert.That(parsed.Body.InnerHtml, Does.Not.Contain("openstreetmap").IgnoreCase);
	}

	#endregion

	#region Chart, form and dashboard

	/// <summary>Checks that a chart carries its figures as data, names its library through the theme, and keeps them readable as a table.</summary>
	/// <param name="type">The type of the chart.</param>
	/// <param name="name">The name of the type in the data.</param>
	[TestCase(DatabaseChartType.Column, "column")]
	[TestCase(DatabaseChartType.Bar, "bar")]
	[TestCase(DatabaseChartType.Line, "line")]
	[TestCase(DatabaseChartType.Donut, "donut")]
	public void AChartCarriesItsFiguresAsData(DatabaseChartType type, string name) {
		var view = new DatabaseView {
			Layout = DatabaseViewLayout.Chart,
			Chart = new DatabaseChart {
				Type = type,
				Categories = ["North", "South <b>"],
				Series = [
					new DatabaseChartSeries { Label = "Sales", Color = Color.Green, Values = [3, null] },
					new DatabaseChartSeries { Label = "Returns", Values = [1.5] }
				],
				Caption = "Sales & returns",
				CategoryAxisTitle = "Region",
				ValueAxisTitle = "Units",
				Stacked = true,
				ShowLegend = true,
				ShowDataLabels = true,
				ValueAxisMaximum = 10,
				Height = 280
			}
		};
		var chart = Render(CreateDatabase(view)).QuerySelector("[data-ln-database-live='chart']");
		Assert.That(chart.GetAttribute("data-ln-require-script"), Does.StartWith("/render-assets/").And.EndWith("/resources/chartjs/chart.umd.min.js"));
		Assert.That(chart.QuerySelector(".ln-database-canvas").GetAttribute("style"), Is.EqualTo("height:280px"));
		Assert.That(chart.QuerySelector("canvas").GetAttribute("aria-label"), Is.EqualTo("Sales & returns"));
		Assert.That(chart.QuerySelector("figcaption").TextContent.Trim(), Is.EqualTo("Sales & returns"));

		// The figures are as given: nothing is counted here.
		var data = ReadData(chart);
		Assert.That(data.GetProperty("type").GetString(), Is.EqualTo(name));
		Assert.That(data.GetProperty("categories").EnumerateArray().Select(category => category.GetString()), Is.EqualTo(new[] { "North", "South <b>" }));
		var series = data.GetProperty("series").EnumerateArray().ToArray();
		Assert.That(series.Select(item => item.GetProperty("label").GetString()), Is.EqualTo(new[] { "Sales", "Returns" }));
		Assert.That(series[0].GetProperty("color").GetString(), Is.EqualTo("green"));
		Assert.That(series[1].GetProperty("color").ValueKind, Is.EqualTo(JsonValueKind.Null));
		Assert.That(series[0].GetProperty("values").EnumerateArray().Select(value => value.ValueKind), Is.EqualTo(new[] { JsonValueKind.Number, JsonValueKind.Null }));
		Assert.That(data.GetProperty("stacked").GetBoolean(), Is.True);
		Assert.That(data.GetProperty("legend").GetBoolean(), Is.True);
		Assert.That(data.GetProperty("labels").GetBoolean(), Is.True);
		Assert.That(data.GetProperty("maximum").GetDouble(), Is.EqualTo(10));
		Assert.That(data.GetProperty("minimum").ValueKind, Is.EqualTo(JsonValueKind.Null));

		// The table has a row for each category and a column for each series, and a cell without a figure is empty.
		var rows = chart.QuerySelectorAll(".ln-database-fallback table tr");
		Assert.That(
			rows.Select(row => string.Join("|", row.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()))),
			Is.EqualTo(new[] { "Region|Sales|Returns", "North|3|1.5", "South <b>||" })
		);
	}

	/// <summary>Checks that a chart of one figure is plain markup, and that a chart without figures shows the empty state.</summary>
	[Test]
	public void AChartOfOneFigureIsPlainMarkup() {
		var view = new DatabaseView {
			Layout = DatabaseViewLayout.Chart,
			Chart = new DatabaseChart { Type = DatabaseChartType.Number, Figure = "1,204", Caption = "Open <orders>" }
		};
		var parsed = Render(CreateDatabase(view));
		Assert.That(parsed.QuerySelector(".ln-database-number-figure").TextContent, Is.EqualTo("1,204"));
		Assert.That(parsed.QuerySelector(".ln-database-number-caption").TextContent, Is.EqualTo("Open <orders>"));
		Assert.That(parsed.QuerySelector("[data-ln-database-live], script"), Is.Null);

		// A chart that was not worked out, or that has no categories or no series, has nothing to draw.
		DatabaseChart[] charts = [null, new DatabaseChart { Type = DatabaseChartType.Column }, new DatabaseChart { Type = DatabaseChartType.Line, Categories = ["One"] }];
		foreach (var chart in charts) {
			var empty = Render(CreateDatabase(view with { Chart = chart }));
			Assert.That(empty.QuerySelector(".ln-database-empty"), Is.Not.Null);
			Assert.That(empty.QuerySelector("[data-ln-database-live]"), Is.Null);
		}
	}

	/// <summary>Checks that a form view shows a disabled field for each column, says that it cannot be submitted, and links to where it can.</summary>
	[Test]
	public void AFormShowsItsFieldsDisabled() {
		var view = new DatabaseView {
			Layout = DatabaseViewLayout.Form,
			Url = "https://example.test/form?a=1&b=2",
			Columns = [new() { Key = "name" }, new() { Key = "when" }, new() { Key = "amount" }, new() { Key = "done" }]
		};
		var parsed = Render(CreateDatabase(view));
		var form = parsed.QuerySelector("fieldset.ln-database-form[disabled]");
		Assert.That(form.QuerySelectorAll(".ln-database-form-field > label").Select(label => label.TextContent), Is.EqualTo(new[] { "Name", "When", "Amount", "Done" }));
		Assert.That(
			form.QuerySelectorAll(".ln-database-form-field > input[disabled]").Select(input => input.GetAttribute("type")),
			Is.EqualTo(new[] { "text", "date", "number", "checkbox" })
		);
		Assert.That(parsed.QuerySelector("form, button, input[type=submit]"), Is.Null);
		Assert.That(form.QuerySelector(".ln-database-form-note").TextContent, Does.Contain("cannot be submitted"));
		Assert.That(form.QuerySelector(".ln-database-form-note a").GetAttribute("href"), Is.EqualTo("https://example.test/form?a=1&b=2"));

		// A form without an address has the note and no link.
		Assert.That(Render(CreateDatabase(view with { Url = null })).QuerySelector(".ln-database-form-note a"), Is.Null);
	}

	/// <summary>Checks that a dashboard lays its widgets out on rows of twelve columns, each widget another view of the database rendered in place.</summary>
	[Test]
	public void ADashboardPlacesOtherViewsOfTheDatabase() {
		var parsed = Render(CreateDatabase(
			new DatabaseView {
				Key = "dashboard",
				Name = "Overview",
				Layout = DatabaseViewLayout.Dashboard,
				Dashboard = [
					new DatabaseDashboardRow { Height = 300, Widgets = [new() { View = "count", Width = 4 }, new() { View = "list", Width = 8 }] },
					new DatabaseDashboardRow { Widgets = [new() { View = "count" }, new() { View = "list" }, new() { View = "table" }] },
					new DatabaseDashboardRow { Widgets = [new() { View = "missing" }, new() { View = "dashboard" }, new() { View = "other-dashboard" }] },
					new DatabaseDashboardRow { Widgets = [new() { View = "table", Width = 40 }] }
				]
			},
			new DatabaseView {
				Key = "count",
				Name = "Count",
				Layout = DatabaseViewLayout.Chart,
				IsWidget = true,
				Chart = new DatabaseChart { Type = DatabaseChartType.Number, Figure = "4" }
			},
			new DatabaseView { Key = "list", Name = "List", Layout = DatabaseViewLayout.List, IsWidget = true },
			new DatabaseView { Key = "table", Name = "Table", Layout = DatabaseViewLayout.Table, IsWidget = true },
			new DatabaseView {
				Key = "other-dashboard",
				Name = "Nested",
				Layout = DatabaseViewLayout.Dashboard,
				IsWidget = true,
				Dashboard = [new DatabaseDashboardRow { Widgets = [new() { View = "dashboard" }] }]
			}
		));

		// A row whose widgets name no view, or a dashboard, is left out. A dashboard inside a dashboard could place itself for ever.
		var rows = parsed.QuerySelectorAll(".ln-database-dashboard > .ln-database-dashboard-row");
		Assert.That(rows, Has.Length.EqualTo(3));
		Assert.That(rows[0].GetAttribute("style"), Is.EqualTo("--ln-dashboard-row-height:300px"));
		Assert.That(rows[1].HasAttribute("style"), Is.False);

		// A widget has the width it was given, an even share without one, and never more than the row.
		Assert.That(
			rows[0].QuerySelectorAll(":scope > .ln-database-widget").Select(widget => widget.GetAttribute("style")),
			Is.EqualTo(new[] { "grid-column:span 4", "grid-column:span 8" })
		);
		Assert.That(rows[1].QuerySelectorAll(":scope > .ln-database-widget").Select(widget => widget.GetAttribute("style")), Is.All.EqualTo("grid-column:span 4"));
		Assert.That(rows[2].QuerySelector(".ln-database-widget").GetAttribute("style"), Is.EqualTo("grid-column:span 12"));

		// Each widget shows its view under the name of the view, and the same view twice has two identifiers.
		var first = rows[0].QuerySelectorAll(":scope > .ln-database-widget");
		Assert.That(first.Select(widget => widget.QuerySelector(".ln-database-widget-title").TextContent), Is.EqualTo(new[] { "Count", "List" }));
		Assert.That(first[0].QuerySelector(".ln-database-number-figure").TextContent, Is.EqualTo("4"));
		Assert.That(first[1].QuerySelectorAll(".ln-database-list-item"), Has.Length.EqualTo(4));
		Assert.That(
			parsed.QuerySelectorAll("table.ln-database").Select(table => table.ParentElement.Id),
			Is.EqualTo(new[] { "database-view-1-2-3-table", "database-view-1-4-1-table" })
		);

		// The widgets are not tabs of their own: the dashboard is the only view.
		Assert.That(parsed.QuerySelectorAll(".ln-database-view"), Has.Length.EqualTo(1));
	}

	/// <summary>Checks that the widgets of a row fill its twelve columns: those without a width share what the sized ones leave.</summary>
	[TestCase(new[] { 0, 0, 0, 0, 0 }, new[] { 3, 3, 2, 2, 2 })]
	[TestCase(new[] { 0, 0, 0, 0, 0, 0, 0 }, new[] { 2, 2, 2, 2, 2, 1, 1 })]
	[TestCase(new[] { 8, 0, 0 }, new[] { 8, 2, 2 })]
	[TestCase(new[] { 6, 0 }, new[] { 6, 6 })]
	[TestCase(new[] { 12, 0 }, new[] { 12, 12 })]
	[TestCase(new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, new[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 })]
	[TestCase(new[] { 40, 4 }, new[] { 12, 4 })]
	public void TheWidgetsOfADashboardRowShareItsColumns(int[] widths, int[] expected) {
		// A width of zero stands for a widget without one.
		var parsed = Render(CreateDatabase(
			new DatabaseView {
				Key = "dashboard",
				Layout = DatabaseViewLayout.Dashboard,
				Dashboard = [
					new DatabaseDashboardRow {
						Widgets = widths.Select(width => new DatabaseDashboardWidget { View = "list", Width = width == 0 ? null : width }).ToArray()
					}
				]
			},
			new DatabaseView { Key = "list", Name = "List", Layout = DatabaseViewLayout.List, IsWidget = true }
		));
		Assert.That(
			parsed.QuerySelectorAll(".ln-database-dashboard-row > .ln-database-widget").Select(widget => widget.GetAttribute("style")),
			Is.EqualTo(expected.Select(span => $"grid-column:span {span}"))
		);
	}

	/// <summary>Checks that a widget which names no view is left out, also when a view has no key either.</summary>
	[Test]
	public void AWidgetThatNamesNoViewIsLeftOut() {
		var parsed = Render(CreateDatabase(
			new DatabaseView {
				Key = "dashboard",
				Layout = DatabaseViewLayout.Dashboard,
				Dashboard = [new DatabaseDashboardRow { Widgets = [new DatabaseDashboardWidget(), new DatabaseDashboardWidget { View = "list" }] }]
			},
			new DatabaseView { Name = "A view without a key", Layout = DatabaseViewLayout.Table, IsWidget = true },
			new DatabaseView { Key = "list", Name = "List", Layout = DatabaseViewLayout.List, IsWidget = true }
		));
		Assert.That(parsed.QuerySelectorAll(".ln-database-widget-title").Select(title => title.TextContent), Is.EqualTo(new[] { "List" }));
	}

	#endregion

	#region Hostile and degenerate input

	/// <summary>Checks that an address which a browser would run instead of following is never a link, in markup or in the data of a drawn view.</summary>
	[TestCase("javascript:alert(1)")]
	[TestCase(" java\tscript:alert(1)")]
	[TestCase("data:text/html,<script>alert(1)</script>")]
	[TestCase("vbscript:run")]
	public void AnAddressThatCouldRunScriptIsNotALink(string address) {
		// Every row, a file and the form carry the address.
		var database = CreateDatabase(
			new DatabaseView { Key = "list", Name = "List", Layout = DatabaseViewLayout.List },
			new DatabaseView { Key = "cards", Name = "Cards", Layout = DatabaseViewLayout.Gallery },
			new DatabaseView { Key = "calendar", Name = "Calendar", Layout = DatabaseViewLayout.Calendar, DateColumn = "when" },
			new DatabaseView { Key = "timeline", Name = "Timeline", Layout = DatabaseViewLayout.Timeline, DateColumn = "when" },
			new DatabaseView { Key = "map", Name = "Map", Layout = DatabaseViewLayout.Map, PlaceColumn = "where" },
			new DatabaseView { Key = "form", Name = "Form", Layout = DatabaseViewLayout.Form, Url = address }
		);
		database = database with {
			Rows = database.Rows
				.Select(row => row with {
					Url = address,
					Cells = row.Cells
						.Select(cell => cell is FilesValue
							? new FilesValue { Files = [new MediaBlock { Type = MediaType.Pdf, Url = address, FileName = "brief.pdf" }] } : cell)
						.ToArray()
				})
				.ToArray()
		};
		var parsed = Render(database, RenderEnvironment.Online);

		// The titles and the file are still named, without a link, and nothing else leads to the address.
		Assert.That(parsed.QuerySelectorAll("[href], [src]").Select(element => element.GetAttribute("href") ?? element.GetAttribute("src")),
			Has.None.Contains("script:").And.None.StartsWith("data:"));
		Assert.That(parsed.QuerySelector(".ln-database-list-title").TextContent, Does.Contain("Alpha"));
		Assert.That(parsed.QuerySelector(".ln-database-list-title a"), Is.Null);
		Assert.That(parsed.Body.TextContent, Does.Contain("brief.pdf"));
		Assert.That(parsed.QuerySelector(".ln-database-form-note a"), Is.Null);

		// The script that draws a view gets no address to open.
		foreach (var (layout, items) in new[] { ("calendar", "events"), ("timeline", "tasks"), ("map", "places") }) {
			var data = ReadData(parsed.QuerySelector($"[data-ln-database-live='{layout}']")).GetProperty(items).EnumerateArray().ToArray();
			Assert.That(data, Is.Not.Empty, layout);
			Assert.That(data.Select(item => item.GetProperty("url").ValueKind), Is.All.EqualTo(JsonValueKind.Null), layout);
		}
	}

	/// <summary>Checks that an address a browser follows stays a link: a path, a web address and a mail address.</summary>
	[TestCase("/rows/a")]
	[TestCase("rows/a.html#part")]
	[TestCase("https://example.test/rows/a")]
	[TestCase("mailto:someone@example.test")]
	public void AnAddressThatNavigatesIsALink(string address) {
		var database = CreateDatabase(new DatabaseView { Layout = DatabaseViewLayout.List });
		database = database with { Rows = [database.Rows[0] with { Url = address }] };
		Assert.That(Render(database).QuerySelector(".ln-database-list-title a").GetAttribute("href"), Is.EqualTo(address));
	}

	/// <summary>Checks that a figure which is not a finite number is drawn as a missing one, since the data of a view cannot hold it.</summary>
	[Test]
	public void AFigureThatIsNotANumberIsMissing() {
		var chart = new DatabaseChart {
			Type = DatabaseChartType.Column,
			Categories = ["One", "Two", "Three", "Four"],
			Series = [new DatabaseChartSeries { Label = "Figures", Values = [1.5, double.NaN, double.PositiveInfinity, null] }],
			ValueAxisMinimum = double.NegativeInfinity,
			ValueAxisMaximum = double.NaN
		};
		var database = CreateDatabase(
			new DatabaseView { Key = "chart", Name = "Chart", Layout = DatabaseViewLayout.Chart, Chart = chart },
			new DatabaseView { Key = "map", Name = "Map", Layout = DatabaseViewLayout.Map, PlaceColumn = "where" }
		);
		database = database with {
			Rows = [
				database.Rows[0],
				database.Rows[2] with { Cells = database.Rows[0].Cells.Select(cell => cell is PlaceValue place ? place with { Latitude = double.NaN } : cell).ToArray() }
			]
		};
		var parsed = Render(database, RenderEnvironment.Online);
		var data = ReadData(parsed.QuerySelector("[data-ln-database-live='chart']"));
		Assert.That(
			data.GetProperty("series")[0].GetProperty("values").EnumerateArray().Select(value => value.ValueKind),
			Is.EqualTo(new[] { JsonValueKind.Number, JsonValueKind.Null, JsonValueKind.Null, JsonValueKind.Null })
		);
		Assert.That(data.GetProperty("minimum").ValueKind, Is.EqualTo(JsonValueKind.Null));
		Assert.That(data.GetProperty("maximum").ValueKind, Is.EqualTo(JsonValueKind.Null));

		// A place without usable coordinates gets no marker.
		Assert.That(ReadData(parsed.QuerySelector("[data-ln-database-live='map']")).GetProperty("places").GetArrayLength(), Is.EqualTo(1));
	}

	/// <summary>Checks that a view or a group which lists a missing key shows the rows it does name.</summary>
	[Test]
	public void AMissingRowKeyNamesNoRow() {
		var listed = Render(CreateDatabase(new DatabaseView { Layout = DatabaseViewLayout.List, Rows = ["c", null, "a"] }));
		Assert.That(listed.QuerySelectorAll(".ln-database-list-title a").Select(title => title.TextContent.Trim()), Is.EqualTo(new[] { "Gamma", "Alpha" }));
		var grouped = Render(CreateDatabase(new DatabaseView {
			Layout = DatabaseViewLayout.List,
			Groups = [new DatabaseViewGroup { Label = "Some", Rows = [null, "b", "c"] }]
		}));
		Assert.That(grouped.QuerySelectorAll(".ln-database-list-title"), Has.Length.EqualTo(2));
	}

	#endregion

	#region Auxiliary

	/// <summary>Renders a database on its own and parses the result.</summary>
	/// <param name="database">The database.</param>
	/// <param name="environment">The environment rendered for.</param>
	private static IDocument Render(DatabaseBlock database, RenderEnvironment environment = RenderEnvironment.Offline)
		=> new HtmlParser().ParseDocument(
			new HtmlRenderer().Render(
				new DocumentBlock { RenderFrame = false, Children = [database] },
				RendererTestData.CreateOptions() with { Environment = environment }
			).Html
		);

	/// <summary>Reads the data that a view carries for the script that draws it.</summary>
	/// <param name="view">The element of the view.</param>
	private static JsonElement ReadData(IElement view)
		=> JsonDocument.Parse(view.QuerySelector(":scope > script[type='application/json']").TextContent).RootElement;

	/// <summary>The two groups that the grouped views are made of. The first names a row that the database does not hold.</summary>
	private static DatabaseViewGroup[] CreateGroups()
		=> [
			new DatabaseViewGroup { Label = "Open", Color = Color.Blue, Rows = ["a", "b", "missing", "d"] },
			new DatabaseViewGroup { Label = "Closed", Color = Color.Green, Rows = ["c"] }
		];

	/// <summary>
	/// Creates a database of four rows with the given views. The first row has a value in every column, the second a title that tries to
	/// end a script, the third a date with a time, and the fourth neither a title, a page nor a date.
	/// </summary>
	/// <param name="views">The views of the database.</param>
	private static DatabaseBlock CreateDatabase(params DatabaseView[] views)
		=> new() {
			Metadata = new Metadata { SourceId = "database-source", Anchor = "database" },
			Title = "Tasks",
			Icon = new Icon { Emoji = "📋" },
			Columns = [
				new DatabaseColumn { Key = "name", Label = "Name", Type = "title", IsTitle = true },
				new DatabaseColumn { Key = "status", Label = "Status", Type = "status" },
				new DatabaseColumn { Key = "when", Label = "When", Type = "date" },
				new DatabaseColumn { Key = "until", Label = "Until", Type = "date" },
				new DatabaseColumn { Key = "where", Label = "Where", Type = "place" },
				new DatabaseColumn { Key = "files", Label = "Files", Type = "files" },
				new DatabaseColumn { Key = "done", Label = "Done", Type = "checkbox" },
				new DatabaseColumn { Key = "amount", Label = "Amount", Type = "number" },
				new DatabaseColumn { Key = "notes", Label = "Notes", Type = "text" }
			],
			Rows = [
				new DatabaseRow {
					Key = "a",
					Title = "Alpha",
					Url = "/rows/a",
					Icon = new Icon { Emoji = "🅰️" },
					CoverUrl = "https://example.test/cover-a.png",
					ContentImageUrl = "https://example.test/content-a.png",
					Cells = [
						CreateText("Alpha"),
						new ChoiceValue { Choices = [new Choice { Label = "Open", Color = Color.Blue }] },
						new DateValue { Date = new Date { Start = _firstDay, End = _firstDay.AddDays(2), IncludeTime = false } },
						new DateValue { Date = new Date { Start = _firstDay.AddDays(18), IncludeTime = false } },
						new PlaceValue { Name = "Quay", Address = "1 Harbour Street", Latitude = -33.86, Longitude = 151.21 },
						new FilesValue { Files = [new MediaBlock { Type = MediaType.Image, Url = "https://example.test/file-a.png" }] },
						new BooleanValue { Boolean = true },
						new NumberValue { Number = 10 },
						CreateText("A note")
					]
				},
				new DatabaseRow {
					Key = "b",
					Title = "Beta </script><script>alert(1)</script>",
					Url = "/rows/b",
					Cells = [
						CreateText("Beta"),
						new ChoiceValue { Choices = [new Choice { Label = "Open", Color = Color.Blue }] },
						new DateValue { Date = new Date { Start = _firstDay.AddDays(3), IncludeTime = false } },
						new DateValue { Date = new Date { Start = _firstDay, IncludeTime = false } },
						new PlaceValue { Address = "An address that nothing looks up" }
					]
				},
				new DatabaseRow {
					Key = "c",
					Title = "Gamma",
					Url = "/rows/c",
					Cells = [
						CreateText("Gamma"),
						new ChoiceValue { Choices = [new Choice { Label = "Closed", Color = Color.Green }] },
						new ComputedValue { Value = new DateValue { Date = new Date { Start = _firstDay.AddDays(7).AddHours(14).AddMinutes(30), IncludeTime = true } } },
						new EmptyValue(),
						new EmptyValue(),
						new FilesValue {
							Files = [
								new MediaBlock { Type = MediaType.Pdf, Url = "https://example.test/file-c.pdf", FileName = "file-c.pdf" },
								new MediaBlock { Type = MediaType.Image, Url = "https://example.test/file-c.png" }
							]
						}
					]
				},
				new DatabaseRow { Key = "d", Cells = [new EmptyValue(), new ChoiceValue { Choices = [new Choice { Label = "Open", Color = Color.Blue }] }] }
			],
			Views = views
		};

	/// <summary>Creates a value of plain text.</summary>
	/// <param name="text">The text.</param>
	private static TextValue CreateText(string text)
		=> new() { Text = [new TextInline { Text = text }] };

	#endregion
}
