// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class PlainTextRenderingTests {
	[TestCase("Standalone <renderer>", TestName = "TextIncludesDocumentTitle")]
	[TestCase("https://example.test/original", TestName = "TextPreservesSourceVisibleLinkOverride")]
	[TestCase("Nested value", TestName = "TextTraversesNestedDatabaseValues")]
	[TestCase("code text fallback", TestName = "TrustedMarkupUsesExplicitTextRepresentation")]
	public void TextIncludesPreparedContent(string expectedText) {
		var text = new TextRenderer().Render(RendererTestData.CreateDocument());
		Assert.That(text, Does.Contain(expectedText));
	}

	[Test]
	public void EmptyTextOverrideSuppressesHtmlOnlyContent() {
		var text = new TextRenderer().Render(RendererTestData.CreateDocument());
		Assert.That(text, Does.Not.Contain("Ignored HTML-only content"));
	}

	/// <summary>Checks that the text of a database without views is the one table it always was, whatever newer members it carries.</summary>
	[Test]
	public void ADatabaseWithoutViewsIsOneTableOfText() {
		var database = new DatabaseBlock {
			Title = "Ignored without views",
			Columns = [new DatabaseColumn { Label = "Name" }, new DatabaseColumn { Label = "Count" }],
			Rows = [
				new DatabaseRow { Key = "a", Title = "Ignored", Cells = [new TextValue { Text = [new TextInline { Text = "First" }] }, new NumberValue { Number = 2 }] }
			]
		};
		Assert.That(RenderText(database), Is.EqualTo(Lines("Name\tCount", "First\t2")));
	}

	/// <summary>Checks that the text of a database with views is its title, then each view under its name, a row to a line.</summary>
	[Test]
	public void ADatabaseWithViewsIsTheTextOfEachView() {
		var text = RenderText(CreateDatabase(
			new DatabaseView { Key = "all", Name = "Everything", Layout = DatabaseViewLayout.Table, Columns = [new() { Key = "status" }, new() { Key = "name" }] },
			new DatabaseView { Key = "cards", Name = "Cards", Layout = DatabaseViewLayout.Gallery, Columns = [new() { Key = "status" }], Rows = ["b", "missing", "a"] },
			new DatabaseView { Key = "hidden", Name = "A widget", Layout = DatabaseViewLayout.List, IsWidget = true }
		));

		// A view that does not show the title column starts each line with the title of the row. A widget is not a view of its own.
		Assert.That(text, Is.EqualTo(Lines(
			"Tasks",
			"Everything",
			"Status\tName",
			"Open\tAlpha",
			"Closed\tBeta",
			"Cards",
			"\tStatus",
			"Beta\tClosed",
			"Alpha\tOpen"
		)));
	}

	/// <summary>Checks that a grouped view of any layout puts its rows under the label and count of each group.</summary>
	/// <param name="layout">The layout of the view.</param>
	[TestCase(DatabaseViewLayout.Table)]
	[TestCase(DatabaseViewLayout.List)]
	[TestCase(DatabaseViewLayout.Board)]
	[TestCase(DatabaseViewLayout.Timeline)]
	public void AGroupedViewHeadsItsRowsWithTheirGroup(DatabaseViewLayout layout) {
		var view = new DatabaseView {
			Name = "Grouped",
			Layout = layout,
			DateColumn = "when",
			Columns = [new() { Key = "name" }],
			Groups = [new DatabaseViewGroup { Label = "Open", Rows = ["a", "missing"] }, new DatabaseViewGroup { Label = "Closed", Rows = ["b"] }]
		};
		Assert.That(RenderText(CreateDatabase(view) with { Title = "" }), Is.EqualTo(Lines("Grouped", "Name", "Open (1)", "Alpha", "Closed (1)", "Beta")));
	}

	/// <summary>Checks that a calendar and a map are their rows as text, with the date or the place among the values.</summary>
	[Test]
	public void ACalendarAndAMapAreTheirRowsAsText() {
		var text = RenderText(CreateDatabase(
			new DatabaseView { Name = "Calendar", Layout = DatabaseViewLayout.Calendar, DateColumn = "when", Columns = [new() { Key = "name" }, new() { Key = "when" }] },
			new DatabaseView { Name = "Map", Layout = DatabaseViewLayout.Map, PlaceColumn = "where", Columns = [new() { Key = "name" }, new() { Key = "where" }] }
		) with { Title = "" });
		Assert.That(text, Is.EqualTo(Lines(
			"Calendar",
			"Name\tWhen",
			"Alpha\t2026-03-02",
			"Beta\t",
			"Map",
			"Name\tWhere",
			"Alpha\tQuay, 1 Harbour Street",
			"Beta\t"
		)));
	}

	/// <summary>Checks that a chart is its figures as text, a form the labels of its fields, and a dashboard the views it places.</summary>
	[Test]
	public void AChartAFormAndADashboardHaveATextForm() {
		var text = RenderText(CreateDatabase(
			new DatabaseView {
				Key = "chart",
				Name = "Chart",
				Layout = DatabaseViewLayout.Chart,
				Chart = new DatabaseChart {
					Type = DatabaseChartType.Column,
					Categories = ["North", "South"],
					Series = [new DatabaseChartSeries { Label = "Sales", Values = [3, null] }, new DatabaseChartSeries { Label = "Returns", Values = [1.5, 2] }],
					Caption = "By region"
				}
			},
			new DatabaseView {
				Key = "number",
				Name = "Number",
				Layout = DatabaseViewLayout.Chart,
				Chart = new DatabaseChart { Type = DatabaseChartType.Number, Figure = "42", Caption = "Open tasks" }
			},
			new DatabaseView { Key = "empty", Name = "No chart", Layout = DatabaseViewLayout.Chart },
			new DatabaseView { Key = "form", Name = "Form", Layout = DatabaseViewLayout.Form, Columns = [new() { Key = "name" }, new() { Key = "when" }] },
			new DatabaseView {
				Key = "dashboard",
				Name = "Dashboard",
				Layout = DatabaseViewLayout.Dashboard,
				Dashboard = [new DatabaseDashboardRow { Widgets = [new() { View = "number" }, new() { View = "missing" }, new() { View = "dashboard" }] }]
			}
		) with { Title = "" });
		Assert.That(text, Is.EqualTo(Lines(
			"Chart",
			"\tSales\tReturns",
			"North\t3\t1.5",
			"South\t\t2",
			"By region",
			"Number",
			"42 Open tasks",
			"No chart",
			"Form",
			"Name",
			"When",
			"Dashboard",
			"Number",
			"42 Open tasks"
		)));
	}

	/// <summary>Checks the text of the blocks and values that have a form of their own.</summary>
	[Test]
	public void TheNewerBlocksAndValuesHaveText() {
		var group = new GroupBlock {
			Children = [
				new HeadingBlock { Level = 4, Text = [new TextInline { Text = "A fourth heading" }] },
				new MediaBlock { Type = MediaType.Embed, Url = "https://example.test/widget" },
				new UnsupportedBlock { Type = "hologram", FallbackText = "A hologram", Diagnostic = "{\"never\":\"shown\"}" },
				new DatabaseBlock {
					Columns = [new DatabaseColumn { Label = "Place" }, new DatabaseColumn { Label = "Address only" }, new DatabaseColumn { Label = "Unknown" }],
					Rows = [
						new DatabaseRow {
							Cells = [
								new PlaceValue { Name = "Town hall", Address = "1 Main Street", Latitude = 1, Longitude = 2 },
								new PlaceValue { Address = "Somewhere" },
								new UnsupportedValue { Text = "Shown", Diagnostic = "{\"never\":\"shown\"}" }
							]
						}
					]
				}
			]
		};
		Assert.That(RenderText(group), Is.EqualTo(Lines(
			"A fourth heading",
			"https://example.test/widget",
			"A hologram",
			"Place\tAddress only\tUnknown",
			"Town hall, 1 Main Street\tSomewhere\tShown"
		)));
	}

	/// <summary>Renders a visual on its own as text, without the line that ends the text of a snippet.</summary>
	/// <param name="node">The visual.</param>
	private static string RenderText(VisualNode node) {
		var text = new TextRenderer().RenderSnippet(node);
		return text.EndsWith(Environment.NewLine, StringComparison.Ordinal) ? text[..^Environment.NewLine.Length] : text;
	}

	/// <summary>Joins lines as the text renderer ends them.</summary>
	/// <param name="lines">The lines.</param>
	private static string Lines(params string[] lines)
		=> string.Concat(lines.Select(line => line + Environment.NewLine));

	/// <summary>Creates a database of two rows with the given views.</summary>
	/// <param name="views">The views of the database.</param>
	private static DatabaseBlock CreateDatabase(params DatabaseView[] views)
		=> new() {
			Title = "Tasks",
			Columns = [
				new DatabaseColumn { Key = "name", Label = "Name", Type = "title", IsTitle = true },
				new DatabaseColumn { Key = "status", Label = "Status", Type = "status" },
				new DatabaseColumn { Key = "when", Label = "When", Type = "date" },
				new DatabaseColumn { Key = "where", Label = "Where", Type = "place" }
			],
			Rows = [
				new DatabaseRow {
					Key = "a",
					Title = "Alpha",
					Cells = [
						new TextValue { Text = [new TextInline { Text = "Alpha" }] },
						new ChoiceValue { Choices = [new Choice { Label = "Open" }] },
						new DateValue { Date = new Date { Start = new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.Zero), IncludeTime = false } },
						new PlaceValue { Name = "Quay", Address = "1 Harbour Street" }
					]
				},
				new DatabaseRow {
					Key = "b",
					Title = "Beta",
					Cells = [new TextValue { Text = [new TextInline { Text = "Beta" }] }, new ChoiceValue { Choices = [new Choice { Label = "Closed" }] }]
				}
			],
			Views = views
		};
}
