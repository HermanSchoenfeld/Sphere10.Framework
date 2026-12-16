// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.VisualRenderer;

public partial class TextRenderer : RecursiveRendererBase<string> {

	protected override string RenderDocument(DocumentBlock document, RenderOptions options)
		=> Render((VisualNode)document);

	protected override string Render(VisualNode node, int index = 0)
		=> node.PlainTextOverride ?? base.Render(node, index);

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

	protected override string Render(TextValue value) => Render(value.Text);

	protected override string Render(NumberValue value) => value.Number != null && !string.IsNullOrEmpty(value.Text) ? value.Text : Render(value.Number);

	protected override string Render(BooleanValue value) => Render(value.Boolean);

	protected override string Render(DateValue value) => Render(value.Date);

	protected override string Render(PeopleValue value) => Merge(value.People.Select(Render));

	protected override string Render(FilesValue value) => Merge(value.Files.Select(file => file.FileName + " (" + file.Url + ")"));

	protected override string Render(ChoiceValue value) => string.Join(", ", value.Choices.Select(choice => choice.Label));

	protected override string Render(ReferenceValue value) => Merge(value.References.Select(RenderReference));

	protected override string Render(LinkValue value) => value.Url ?? value.Label;

	protected override string Render(CompoundValue value) => Merge(value.Values.Select(Render));

	protected override string Render(ComputedValue value) => Render(value.Value);

	protected override string Render(UnsupportedValue value) => value.Text;

	#endregion

	#region Text

	protected override string Render(VisualInline text)
		=> text.PlainTextOverride ?? base.Render(text);

	protected override string Render(IEnumerable<VisualInline> text)
		=> Merge(text.Select(Render));

	protected override string Render(EquationInline text) => text.Expression;

	protected override string Render(TextInline text) {
		var isUrl = !string.IsNullOrWhiteSpace(text.Url);
		var urlInfo = isUrl ? (Url: text.Url, Icon: string.Empty, Indicator: string.Empty) : default;
		return RenderText(text.Text, isUrl, text.Style.Bold, text.Style.Italic, text.Style.StrikeThrough, text.Style.Underline, text.Style.Code, text.Style.Color, urlInfo);
	}

	protected override string Render(ReferenceInline text) => RenderReference(text.Reference);

	protected override string Render(PersonInline text) => Render(text.Person);

	protected override string Render(DateInline text) => Render(text.Date);

	protected override string Render(BadgeInline text) => text.Text;

	protected override string RenderText(string content, bool isUrl, bool isBold, bool isItalic, bool isStrikeThrough, bool isUnderline, bool isCode, Color color, (string Url, string Icon, string Indicator) urlInfo = default)
		=> (isUrl ? urlInfo.Url : content) ?? string.Empty;

	#endregion

	#region Page

	protected override string Render(DocumentBlock page)
		=> (page.ShowPageHeader ? page.Title + Environment.NewLine + page.Name + Environment.NewLine : string.Empty) +
		   RenderChildPageItems() + Environment.NewLine;

	protected override string Render(TemplateBlock template) => Merge(template.Slots.Values.Select(node => Render(node)));

	protected override string Render(GroupBlock group) => RenderChildPageItems();

	protected override string Render(TableBlock table) => RenderChildPageItems();

	protected override string Render(TableRowBlock row)
		=> Merge(row.Cells.Select(cell => Render(cell.Text))) + Environment.NewLine;

	protected override string Render(TableCellBlock cell) => Render(cell.Text);

	protected override string Render(BreadcrumbBlock breadcrumb)
		=> Merge(breadcrumb.Items.Select(item => $"{item.Reference.Label} ({item.Reference.Url})")) + Environment.NewLine;

	protected override string RenderBulletedList(ListBlock bullets)
		=> Merge(bullets.Items.Select((bullet, index) => Render((VisualNode)bullet, bullets.Start + index))) + Environment.NewLine;

	protected override string RenderBulletedItem(int number, ListItemBlock block)
		=> Render(block.Text) + Environment.NewLine + RenderChildPageItems();

	protected override string RenderNumberedList(ListBlock items)
		=> Merge(items.Items.Select((item, index) => Render((VisualNode)item, items.Start + index)));

	protected override string RenderNumberedItem(int number, ListItemBlock block)
		=> Render(block.Text) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(CalloutBlock block)
		=> Render(block.Text) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(HeadingBlock block)
		=> Render(block.Text) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(ParagraphBlock block)
		=> Render(block.Text) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(ToDoBlock block)
		=> Render(block.Text) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(ToggleBlock block)
		=> Render(block.Text) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(TabsBlock block) => RenderChildPageItems();

	protected override string Render(TabBlock block)
		=> Render(block.Text) + Environment.NewLine + RenderChildPageItems();

	protected override string Render(CodeBlock block) => block.Code + Environment.NewLine;

	protected override string Render(ColumnBlock block) => RenderChildPageItems();

	protected override string Render(ColumnListBlock block) => RenderChildPageItems() + Environment.NewLine;

	protected override string Render(DividerBlock block) => "================================================" + Environment.NewLine;

	protected override string Render(EquationBlock block) => block.Expression + Environment.NewLine;

	protected override string Render(QuoteBlock block) => "\"" + Render(block.Text) + "\"" + Environment.NewLine + RenderChildPageItems();

	protected override string Render(TableOfContentsBlock block)
		=> "Table of Contents" + Environment.NewLine + Merge(block.Entries.Select(entry => RenderReference(entry.Reference) + Environment.NewLine));

	protected override string Render(ReferenceBlock block) => RenderReference(block.Reference) + Environment.NewLine;

	protected virtual string RenderReference(Reference reference) => reference.PlainTextOverride ?? reference.Label;

	protected override string Render(RawHtmlBlock block) => block.Text + Environment.NewLine;

	protected override string RenderUnsupported(VisualNode node)
		=> (node is UnsupportedBlock unsupported ? unsupported.FallbackText : string.Empty) + Environment.NewLine;

	protected override string Render(BookmarkBlock block)
		=> (string.IsNullOrWhiteSpace(block.Title) ? block.Url : block.Title + " (" + block.Url + ")") + Environment.NewLine +
			block.Description + Environment.NewLine + Render(block.Caption) + Environment.NewLine;

	protected override string Render(MediaBlock block)
		=> block.Type switch {
			MediaType.File => Render(block.Caption) + Environment.NewLine,
			MediaType.Image => $"Image ({block.Url}) {Render(block.Caption)}" + Environment.NewLine,
			MediaType.Audio => $"Audio ({block.Url})" + Environment.NewLine,
			MediaType.Pdf => Render(block.Caption) + $"PDF: {block.Url}",
			MediaType.Video => $"[{(block.Provider == EmbedProvider.None ? "Video" : block.Provider)}]({block.ProviderId ?? block.Url}) {Render(block.Caption)}" + Environment.NewLine,
			MediaType.Embed => block.Url + Environment.NewLine,
			_ => RenderUnsupported(block)
		};

	protected override string Render(DatabaseBlock database) {
		// A database with views is the text of each view under its name, and one without views stays the one table.
		if (database.Views.Length > 0)
			return (database.Title.IsNullOrWhiteSpace() ? string.Empty : database.Title + Environment.NewLine) +
				Merge(database.Views.Where(view => !view.IsWidget).Select(view => view.Name + Environment.NewLine + RenderDatabaseView(database, view)));
		return string.Join("\t", database.Columns.Select(column => column.Label)) + Environment.NewLine +
				   Merge(database.Rows.Select(row => string.Join(
					   "\t",
					   database.Columns.Select((column, index) => index < row.Cells.Length ? Render(row.Cells[index]) : string.Empty)
				   ) + Environment.NewLine));
	}

	#endregion

	#region Database views

	/// <summary>
	/// Renders what one view of a database shows as text. A chart is its figures, a form the labels of its fields and a dashboard the
	/// views it places. Every other layout is its rows, a line each, under the heading of their group when the view is grouped.
	/// </summary>
	/// <param name="database">The database.</param>
	/// <param name="view">The view.</param>
	protected virtual string RenderDatabaseView(DatabaseBlock database, DatabaseView view) {
		var content = new DatabaseViewContent(database, view);
		switch (view.Layout) {
			case DatabaseViewLayout.Chart:
				return RenderChart(view.Chart);
			case DatabaseViewLayout.Form:
				return Merge(content.Columns.Select(column => column.Definition.Label + Environment.NewLine));
			case DatabaseViewLayout.Dashboard:
				// A dashboard does not place a dashboard, which could place it in turn.
				return Merge(view.Dashboard
					.SelectMany(row => row.Widgets)
					.Where(widget => !widget.View.IsNullOrWhiteSpace())
					.Select(widget => database.Views.FirstOrDefault(placed => placed.Key == widget.View && placed.Layout != DatabaseViewLayout.Dashboard))
					.Where(placed => placed != null)
					.Select(placed => placed.Name + Environment.NewLine + RenderDatabaseView(database, placed)));
		}

		// The labels of the columns head the rows. A view that shows no title column starts each line with the title of the row.
		// Every value keeps its place on the line, so an empty one still has its tab.
		var showTitle = !content.Columns.Any(column => column.Definition.IsTitle);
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
	protected virtual string RenderRows(DatabaseViewContent content, IEnumerable<DatabaseRow> rows, bool showTitle)
		=> Merge(rows.Select(row =>
			(showTitle ? row.Title + "\t" : string.Empty) +
			string.Join("\t", content.Columns.Select(column => Render(content.GetCell(row, column)))) +
			Environment.NewLine
		));

	/// <summary>Renders the figures of a chart as text: its one figure, or a line for each category with the figure of each series.</summary>
	/// <param name="chart">The chart, or null for a view without one.</param>
	protected virtual string RenderChart(DatabaseChart chart) {
		if (chart == null)
			return string.Empty;
		if (chart.Type == DatabaseChartType.Number)
			return new[] { chart.Figure, chart.Caption }.Where(part => !part.IsNullOrWhiteSpace()).ToDelimittedString(" ") + Environment.NewLine;

		// The names of the series head the figures, and the caption follows them.
		return "\t" + string.Join("\t", chart.Series.Select(series => series.Label)) + Environment.NewLine +
			Merge(chart.Categories.Select((category, index) =>
				category + "\t" +
				string.Join("\t", chart.Series.Select(series => index < series.Values.Length ? Render(series.Values[index]) : string.Empty)) +
				Environment.NewLine
			)) +
			(chart.Caption.IsNullOrWhiteSpace() ? string.Empty : chart.Caption + Environment.NewLine);
	}

	#endregion
}
