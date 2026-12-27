// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data.Forms;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Sphere10.Framework.Web.VisualRenderer;

public partial class TextRenderer : RecursiveRendererBase<string> {

	protected override string RenderDocument(PageBase page, RenderOptions options)
		=> Render((Node)page);

	protected override string Render(Node node, int index = 0)
		=> node.PlainText ?? base.Render(node, index);

	protected override string Merge(IEnumerable<string> outputs)
		=> string.Concat(outputs);

	#region Values

	protected override string Render(bool? value)
		=> value == null ? string.Empty : value.Value ? "[X]" : "[ ]";

	protected override string Render(double? value)
		=> value?.ToString("G", CultureInfo.InvariantCulture) ?? string.Empty;

	protected override string Render(Person person)
		=> !string.IsNullOrWhiteSpace(person.Name) ? person.Name + " <" + person.Email + ">" : person.Email ?? string.Empty;

	protected override string Render(Date date)
		=> VisualFormatting.Date(date);

	protected override string Render(EmptyValue value) => string.Empty;

	protected override string Render(TextValue value) => RenderContent(value.Content);

	protected override string Render(NumberValue value) => value.HasNumber && !string.IsNullOrEmpty(value.Text) ? value.Text : Render(VisualFormatting.Number(value.Number));

	protected override string Render(BooleanValue value) => Render((bool?)value.Value);

	protected override string Render(DateValue value) => Render(value.Date);

	protected override string Render(PeopleValue value) => Merge(value.People.Select(Render));

	protected override string Render(FilesValue value) => Merge(value.Files.Select(file => file.FileName + " (" + file.Url + ")"));

	protected override string Render(ChoiceValue value) => string.Join(", ", value.Choices.Select(choice => choice.Label));

	protected override string Render(ReferenceValue value) => Merge(value.References.Select(Render));

	protected override string Render(LinkValue value) => value.Url ?? value.Label;

	protected override string Render(CompoundValue value) => Merge(value.Values.Select(Render));

	protected override string Render(ComputedValue value) => Render(value.Value);

	protected override string Render(UnsupportedValue value) => value.Text;

	#endregion

	#region Text

	/// <summary>
	/// Writes text plainly: each string as it is, except inside a link, which writes its address in place of its text. An inline element's
	/// own plain text stands in for it.
	/// </summary>
	/// <param name="content">The text, or null for none.</param>
	protected override string RenderContent(IEnumerable<object> content)
		=> RenderContent(content, null);

	protected override string Render(Inline text)
		=> text.PlainText ?? base.Render(text);

	protected override string Render(Equation text) => text.Expression;

	protected override string Render(Reference text) => text.PlainText ?? text.Label;

	protected override string Render(Badge text) => text.Text;

	protected override string RenderText(string content, bool isUrl, bool isBold, bool isItalic, bool isStrikeThrough, bool isUnderline, bool isCode, Color color, (string Url, string Icon, string Indicator) urlInfo = default)
		=> (isUrl ? urlInfo.Url : content) ?? string.Empty;

	private string RenderContent(IEnumerable<object> content, string url)
		=> content == null ? string.Empty : Merge(content.Select(item => item switch {
			null => string.Empty,
			string text => string.IsNullOrWhiteSpace(url) ? text : url,
			Break => string.IsNullOrWhiteSpace(url) ? "\n" : url,
			InlineContainer container => container.PlainText ?? RenderContent(container.Content, container is Link link ? link.Url : url),
			Inline inline => Render(inline),
			_ => throw new InvalidOperationException($"Text cannot hold a {item.GetType().Name}.")
		}));

	#endregion

	#region Page

	protected override string Render(Page page) => RenderPageContent(page);

	protected override string Render(PagePart part) => RenderPageContent(part);

	/// <summary>Writes the content of a page or of a part of one: its title and name when it shows them, then its blocks.</summary>
	/// <param name="page">The page or part.</param>
	protected virtual string RenderPageContent(IPageContent page)
		=> (page.ShowTitle ? page.Title + Environment.NewLine + page.Name + Environment.NewLine : string.Empty) +
		   RenderChildPageItems() + Environment.NewLine;

	protected override string Render(SectionedPage page)
		=> Merge(page.Sections.Select((section, index) => Render(section, index))) + Environment.NewLine;

	protected override string Render(ArticlesPage page)
		=> Merge(page.Articles.Select(RenderSummary)) + Environment.NewLine;

	protected override string Render(LibraryPage page)
		=> page.Article != null
			? Render((Node)page.Article)
			: Line(page.Heading) + Line(page.Lead) + Merge(page.Articles.Select(RenderSummary)) + Environment.NewLine;

	protected override string Render(GalleryPage page)
		=> Merge(page.Cards.Select(card => Line(card.Title) + Line(card.Summary))) + Environment.NewLine;

	/// <summary>Writes the summary of an article: its title, then its summary.</summary>
	/// <param name="summary">The summary.</param>
	protected virtual string RenderSummary(ArticleSummary summary)
		=> Line(summary.Title) + Line(summary.Summary);

	protected override string Render(LibraryNavigation navigation)
		=> Merge(Flatten(navigation.Items).Select(item => item.Title + Environment.NewLine));

	protected override string Render(Template template) => Merge(template.Slots.Select((slot, index) => Render(slot, index)));

	protected override string Render(Group group) => RenderChildPageItems();

	protected override string Render(Table table) => RenderChildPageItems();

	protected override string Render(TableRow row)
		=> Merge(row.Cells.Select(cell => RenderContent(cell.Content))) + Environment.NewLine;

	protected override string Render(TableCell cell) => RenderContent(cell.Content);

	protected override string Render(Breadcrumb breadcrumb)
		=> Merge(breadcrumb.Items.Select(item => $"{item.Label} ({item.Url})")) + Environment.NewLine;

	protected override string RenderBulletedList(BulletedList bullets)
		=> Merge(bullets.Items.Select((bullet, index) => Render((Node)bullet, 1 + index))) + Environment.NewLine;

	protected override string RenderBulletedItem(int number, ListItem block)
		=> RenderContent(block.Content) + Environment.NewLine + RenderChildPageItems();

	protected override string RenderNumberedList(NumberedList items)
		=> Merge(items.Items.Select((item, index) => Render((Node)item, items.Start + index)));

	protected override string RenderNumberedItem(int number, ListItem block)
		=> RenderContent(block.Content) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(Callout block)
		=> RenderContent(block.Content) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(Heading block)
		=> RenderContent(block.Content) + Environment.NewLine + RenderChildPageItems();

	/// <summary>Writes typed text as its phrases, one to a line.</summary>
	/// <param name="block">The typed text.</param>
	protected override string Render(TypedText block)
		=> Merge(block.Phrases.Where(phrase => phrase is { IsEmpty: false }).Select(phrase => RenderContent(phrase.Content) + Environment.NewLine));

	protected override string Render(Carousel block) => Merge(block.Slides.Select((slide, index) => Render((Node)slide, index)));

	/// <summary>Writes a slide as its blocks. Its title names it to its author and is not shown, so it is not written.</summary>
	/// <param name="block">The slide.</param>
	protected override string Render(Slide block) => RenderChildPageItems();

	protected override string Render(Paragraph block)
		=> RenderContent(block.Content) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(ToDo block)
		=> RenderContent(block.Content) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(Toggle block)
		=> RenderContent(block.Summary.Content) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(Tabs block) => RenderChildPageItems();

	protected override string Render(Tab block)
		=> block.Title + Environment.NewLine + RenderChildPageItems();

	protected override string Render(CodeBlock block) => block.Code + Environment.NewLine;

	protected override string Render(Column block) => RenderChildPageItems();

	protected override string Render(Columns block) => RenderChildPageItems() + Environment.NewLine;

	protected override string Render(Divider block) => "================================================" + Environment.NewLine;

	protected override string Render(EquationBlock block) => block.Expression + Environment.NewLine;

	protected override string Render(Quote block) => "\"" + RenderContent(block.Content) + "\"" + Environment.NewLine + RenderChildPageItems();

	protected override string Render(TableOfContents block)
		=> "Table of Contents" + Environment.NewLine + Merge(block.Entries.Select(entry => entry.Label + Environment.NewLine));

	protected override string Render(ReferenceBlock block) => block.Label + Environment.NewLine;

	/// <summary>Writes HTML as the end of a line. Its text, when it has some, is its <see cref="Node.PlainText"/>.</summary>
	/// <param name="block">The HTML.</param>
	protected override string Render(Html block) => Environment.NewLine;

	protected override string RenderUnsupported(Node node)
		=> (node is Unsupported unsupported ? unsupported.FallbackText : string.Empty) + Environment.NewLine;

	protected override string Render(Bookmark block)
		=> (string.IsNullOrWhiteSpace(block.Title) ? block.Url : block.Title + " (" + block.Url + ")") + Environment.NewLine +
			block.Description + Environment.NewLine + RenderContent(block.Caption.Content) + Environment.NewLine;

	protected override string Render(Media block)
		=> block switch {
			File => RenderContent(block.Caption.Content) + Environment.NewLine,
			Image => $"Image ({block.Url}) {RenderContent(block.Caption.Content)}" + Environment.NewLine,
			Audio => $"Audio ({block.Url})" + Environment.NewLine,
			Pdf => RenderContent(block.Caption.Content) + $"PDF: {block.Url}",
			Video => $"[{(block.Provider == EmbedProvider.None ? "Video" : block.Provider)}]({block.ProviderId ?? block.Url}) {RenderContent(block.Caption.Content)}" + Environment.NewLine,
			Embed => block.Url + Environment.NewLine,
			_ => RenderUnsupported(block)
		};

	protected override string Render(Database database) {
		// A database with views is the text of each view under its name, and one without views stays the one table.
		if (database.Views.Length > 0)
			return (database.Title.IsNullOrWhiteSpace() ? string.Empty : database.Title + Environment.NewLine) +
				Merge(database.Views.Where(view => !view.Widget).Select(view => view.Name + Environment.NewLine + RenderDatabaseView(database, view)));
		return string.Join("\t", database.Properties.Select(property => property.Label)) + Environment.NewLine +
				   Merge(database.Records.Select(record => string.Join(
					   "\t",
					   database.Properties.Select((property, index) => Render(record.GetValue(property, index)))
				   ) + Environment.NewLine));
	}

	private static IEnumerable<LibraryItem> Flatten(IEnumerable<LibraryItem> items)
		=> items.SelectMany(item => new[] { item }.Concat(Flatten(item switch {
			Book book => book.Items,
			Topic topic => topic.Items,
			_ => []
		})));

	#endregion

	#region Database views

	/// <summary>
	/// Renders what one view of a database shows as text. A chart is its figures, a form the labels of its fields and a dashboard the
	/// views it places. Every other layout is its rows, a line each, under the heading of their group when the view is grouped.
	/// </summary>
	/// <param name="database">The database.</param>
	/// <param name="view">The view.</param>
	protected virtual string RenderDatabaseView(Database database, View view) {
		var content = new DatabaseViewContent(database, view);
		switch (view.Layout) {
			case ViewLayout.Chart:
				return RenderChart(view.Chart);
			case ViewLayout.Form:
				return Merge(content.Columns.Select(column => column.Definition.Label + Environment.NewLine));
			case ViewLayout.Dashboard:
				// A dashboard does not place a dashboard, which could place it in turn.
				return Merge(view.Dashboard
					.SelectMany(row => row.Widgets)
					.Where(widget => !widget.View.IsNullOrWhiteSpace())
					.Select(widget => database.Views.FirstOrDefault(placed => placed.Key == widget.View && placed.Layout != ViewLayout.Dashboard))
					.Where(placed => placed != null)
					.Select(placed => placed.Name + Environment.NewLine + RenderDatabaseView(database, placed)));
		}

		// The labels of the columns head the rows. A view that shows no title column starts each line with the title of the row.
		// Every value keeps its place on the line, so an empty one still has its tab.
		var showTitle = !content.Columns.Any(column => column.Definition.Title);
		var header = (showTitle ? "\t" : string.Empty) + string.Join("\t", content.Columns.Select(column => column.Definition.Label)) + Environment.NewLine;
		return content.Groups.Length == 0
			? header + RenderRows(content, content.Rows, showTitle)
			: header + Merge(
				content.Groups.Select(group => $"{group.Definition.Label} ({group.Rows.Length})" + Environment.NewLine + RenderRows(content, group.Rows, showTitle))
			);
	}

	/// <summary>Renders rows of a view as lines of text, with a tab between the values of the columns the view shows.</summary>
	/// <param name="content">What the view shows.</param>
	/// <param name="rows">The rows to render.</param>
	/// <param name="showTitle">Whether each line starts with the title of its row.</param>
	protected virtual string RenderRows(DatabaseViewContent content, IEnumerable<Record> rows, bool showTitle)
		=> Merge(rows.Select(row =>
			(showTitle ? row.Title + "\t" : string.Empty) +
			string.Join("\t", content.Columns.Select(column => Render(content.GetCell(row, column)))) +
			Environment.NewLine
		));

	/// <summary>Renders the figures of a chart as text: its one figure, or a line for each category with the figure of each series.</summary>
	/// <param name="chart">The chart, or null for a view without one.</param>
	protected virtual string RenderChart(Chart chart) {
		if (chart == null)
			return string.Empty;
		if (chart.Type == ChartType.Number)
			return new[] { chart.Figure, chart.Caption }.Where(part => !part.IsNullOrWhiteSpace()).ToDelimittedString(" ") + Environment.NewLine;

		// The names of the series head the figures, and the caption follows them.
		return "\t" + string.Join("\t", chart.Series.Select(series => series.Label)) + Environment.NewLine +
			Merge(chart.Categories.Select((category, index) =>
				category + "\t" +
				string.Join("\t", chart.Series.Select(series => index < series.Values.Length ? Render(VisualFormatting.Number(series.Values[index])) : string.Empty)) +
				Environment.NewLine
			)) +
			(chart.Caption.IsNullOrWhiteSpace() ? string.Empty : chart.Caption + Environment.NewLine);
	}

	#endregion
}
