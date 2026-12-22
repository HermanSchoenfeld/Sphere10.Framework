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
		var database = new Database {
			Title = "Ignored without views",
			Properties = [new Property { Label = "Name" }, new Property { Label = "Count" }],
			Records = [
				new Record { Key = "a", Title = "Ignored", Values = [new TextValue { Content = ["First"] }, new NumberValue { Number = 2 }] }
			]
		};
		Assert.That(RenderText(database), Is.EqualTo(Lines("Name\tCount", "First\t2")));
	}

	/// <summary>Checks that the text of a database with views is its title, then each view under its name, a row to a line.</summary>
	[Test]
	public void ADatabaseWithViewsIsTheTextOfEachView() {
		var text = RenderText(CreateDatabase(
			new View { Key = "all", Name = "Everything", Layout = ViewLayout.Table, Columns = [new() { Key = "status" }, new() { Key = "name" }] },
			new View { Key = "cards", Name = "Cards", Layout = ViewLayout.Gallery, Columns = [new() { Key = "status" }], Rows = ["b", "missing", "a"] },
			new View { Key = "hidden", Name = "A widget", Layout = ViewLayout.List, Widget = true }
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
	[TestCase(ViewLayout.Table)]
	[TestCase(ViewLayout.List)]
	[TestCase(ViewLayout.Board)]
	[TestCase(ViewLayout.Timeline)]
	public void AGroupedViewHeadsItsRowsWithTheirGroup(ViewLayout layout) {
		var view = new View {
			Name = "Grouped",
			Layout = layout,
			DateColumn = "when",
			Columns = [new() { Key = "name" }],
			Groups = [new ViewGroup { Label = "Open", Rows = ["a", "missing"] }, new ViewGroup { Label = "Closed", Rows = ["b"] }]
		};
		Assert.That(RenderText(CreateDatabase(view) with { Title = "" }), Is.EqualTo(Lines("Grouped", "Name", "Open (1)", "Alpha", "Closed (1)", "Beta")));
	}

	/// <summary>Checks that a calendar and a map are their rows as text, with the date or the place among the values.</summary>
	[Test]
	public void ACalendarAndAMapAreTheirRowsAsText() {
		var text = RenderText(CreateDatabase(
			new View { Name = "Calendar", Layout = ViewLayout.Calendar, DateColumn = "when", Columns = [new() { Key = "name" }, new() { Key = "when" }] },
			new View { Name = "Map", Layout = ViewLayout.Map, PlaceColumn = "where", Columns = [new() { Key = "name" }, new() { Key = "where" }] }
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
			new View {
				Key = "chart",
				Name = "Chart",
				Layout = ViewLayout.Chart,
				Chart = new Chart {
					Type = ChartType.Column,
					Categories = ["North", "South"],
					Series = [new Series { Label = "Sales", Values = [3, double.NaN] }, new Series { Label = "Returns", Values = [1.5, 2] }],
					Caption = "By region"
				}
			},
			new View {
				Key = "number",
				Name = "Number",
				Layout = ViewLayout.Chart,
				Chart = new Chart { Type = ChartType.Number, Figure = "42", Caption = "Open tasks" }
			},
			new View { Key = "empty", Name = "No chart", Layout = ViewLayout.Chart },
			new View { Key = "form", Name = "Form", Layout = ViewLayout.Form, Columns = [new() { Key = "name" }, new() { Key = "when" }] },
			new View {
				Key = "dashboard",
				Name = "Dashboard",
				Layout = ViewLayout.Dashboard,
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
		var group = new Group {
			Children = [
				new Heading { Level = 4, Content = ["A fourth heading"] },
				new Embed { Url = "https://example.test/widget" },
				new Unsupported { Kind = "hologram", FallbackText = "A hologram", Diagnostic = "{\"never\":\"shown\"}" },
				new Database {
					Properties = [new Property { Label = "Place" }, new Property { Label = "Address only" }, new Property { Label = "Unknown" }],
					Records = [
						new Record {
							Values = [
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
	private static string RenderText(Node node) {
		var text = new TextRenderer().RenderSnippet(node);
		return text.EndsWith(Environment.NewLine, StringComparison.Ordinal) ? text[..^Environment.NewLine.Length] : text;
	}

	/// <summary>Joins lines as the text renderer ends them.</summary>
	/// <param name="lines">The lines.</param>
	private static string Lines(params string[] lines)
		=> string.Concat(lines.Select(line => line + Environment.NewLine));

	/// <summary>Creates a database of two rows with the given views.</summary>
	/// <param name="views">The views of the database.</param>
	private static Database CreateDatabase(params View[] views)
		=> new() {
			Title = "Tasks",
			Properties = [
				new Property { Key = "name", Label = "Name", Type = "title", Title = true },
				new Property { Key = "status", Label = "Status", Type = "status" },
				new Property { Key = "when", Label = "When", Type = "date" },
				new Property { Key = "where", Label = "Where", Type = "place" }
			],
			Records = [
				new Record {
					Key = "a",
					Title = "Alpha",
					Values = [
						new TextValue { Content = ["Alpha"] },
						new ChoiceValue { Choices = [new Choice { Label = "Open" }] },
						new DateValue { Date = new Date { Start = new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.Zero), Time = false } },
						new PlaceValue { Name = "Quay", Address = "1 Harbour Street" }
					]
				},
				new Record {
					Key = "b",
					Title = "Beta",
					Values = [new TextValue { Content = ["Beta"] }, new ChoiceValue { Choices = [new Choice { Label = "Closed" }] }]
				}
			],
			Views = views
		};
}
