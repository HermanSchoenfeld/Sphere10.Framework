// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// A view is read from Notion's JSON with the configuration class of its layout, whose members say how the layout presents the
/// pages: the columns of a table and their widths, the cards of a gallery or board, the dates of a calendar or timeline, the figures
/// of a chart and the widgets of a dashboard.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class ViewTests {

	/// <summary>The configuration of a view is read as the class of the view's layout.</summary>
	[TestCase("table", typeof(TableViewConfiguration))]
	[TestCase("board", typeof(BoardViewConfiguration))]
	[TestCase("calendar", typeof(CalendarViewConfiguration))]
	[TestCase("timeline", typeof(TimelineViewConfiguration))]
	[TestCase("gallery", typeof(GalleryViewConfiguration))]
	[TestCase("list", typeof(ListViewConfiguration))]
	[TestCase("map", typeof(MapViewConfiguration))]
	[TestCase("form", typeof(FormViewConfiguration))]
	[TestCase("chart", typeof(ChartViewConfiguration))]
	[TestCase("dashboard", typeof(DashboardViewConfiguration))]
	[TestCase("layout_of_tomorrow", typeof(UnknownViewConfiguration))]
	public void ConfigurationIsReadAsTheClassOfItsLayout(string layout, Type expectedClass) {
		// Read a view of the layout whose configuration holds nothing but its type.
		var view = Read($$"""{ "object": "view", "id": "view-1", "type": "{{layout}}", "configuration": { "type": "{{layout}}" } }""");

		// The view keeps the layout's name, and the configuration has the layout's class.
		Assert.That(view.Type.ToString(), Is.EqualTo(layout));
		Assert.That(view.Configuration, Is.TypeOf(expectedClass));
	}

	/// <summary>A table view tells its columns in order, with their visibility, widths and wrapping, and how it groups its rows.</summary>
	[Test]
	public void TableConfigurationTellsItsColumnsAndGroups() {
		// Read a table view with three columns, of which one is hidden, grouped by a status.
		var view = Read(
			"""
			{
				"object": "view", "id": "view-1", "type": "table", "name": "All tasks", "data_source_id": "source-1",
				"dashboard_view_id": "view-9",
				"filter": { "property": "Done", "checkbox": { "equals": false } },
				"sorts": [ { "property": "Due", "direction": "ascending" } ],
				"quick_filters": { "Owner": { "people": { "contains": "user-1" } } },
				"configuration": {
					"type": "table",
					"properties": [
						{ "property_id": "title", "property_name": "Name", "visible": true, "width": 320, "wrap": true },
						{ "property_id": "a%3Db", "property_name": "Due", "visible": true, "width": 120, "date_format": "relative", "time_format": "24_hour" },
						{ "property_id": "c%3Fd", "property_name": "Notes", "visible": false }
					],
					"group_by": { "type": "status", "property_id": "s%7Et", "property_name": "State", "group_by": "group", "sort": { "type": "manual" },
						"hide_empty_groups": true },
					"subtasks": { "property_id": "p%40r", "display_mode": "show", "filter_scope": "parents" },
					"wrap_cells": false,
					"frozen_column_index": 0,
					"show_vertical_lines": true,
					"a_member_of_tomorrow": 7
				}
			}
			"""
		);

		// The view names its data source and its dashboard, and keeps the filter, the sort and the quick filter as Notion sent them.
		Assert.That(view.DataSourceId, Is.EqualTo("source-1"));
		Assert.That(view.DashboardViewId, Is.EqualTo("view-9"));
		Assert.That((string)view.Filter["property"], Is.EqualTo("Done"));
		Assert.That(view.Sorts.Single().Property, Is.EqualTo("Due"));
		Assert.That(view.Sorts.Single().Direction, Is.EqualTo("ascending"));
		Assert.That((string)view.QuickFilters["Owner"]["people"]["contains"], Is.EqualTo("user-1"));

		// The columns are in the view's order, each with what the view says about it.
		var table = (TableViewConfiguration)view.Configuration;
		Assert.That(table.Properties.Select(property => property.PropertyName), Is.EqualTo(new[] { "Name", "Due", "Notes" }));
		Assert.That(table.Properties.Select(property => property.Visible), Is.EqualTo(new bool?[] { true, true, false }));
		Assert.That(table.Properties.Select(property => property.Width), Is.EqualTo(new int?[] { 320, 120, null }));
		Assert.That(table.Properties[0].Wrap, Is.True);
		Assert.That(table.Properties[1].DateFormat, Is.EqualTo("relative"));
		Assert.That(table.Properties[1].TimeFormat, Is.EqualTo("24_hour"));

		// The grouping, the sub-items and the table's own switches are read.
		Assert.That(table.GroupBy.Type, Is.EqualTo("status"));
		Assert.That(table.GroupBy.PropertyName, Is.EqualTo("State"));
		Assert.That((string)table.GroupBy.GroupBy, Is.EqualTo("group"));
		Assert.That(table.GroupBy.Sort.Type, Is.EqualTo("manual"));
		Assert.That(table.GroupBy.HideEmptyGroups, Is.True);
		Assert.That(table.Subtasks.DisplayMode, Is.EqualTo("show"));
		Assert.That(table.WrapCells, Is.False);
		Assert.That(table.FrozenColumnIndex, Is.Zero);
		Assert.That(table.ShowVerticalLines, Is.True);

		// A member this library does not name is kept.
		Assert.That((int)table.AdditionalData["a_member_of_tomorrow"], Is.EqualTo(7));
	}

	/// <summary>A gallery and a board tell where the image of a card comes from and how the card is laid out.</summary>
	[Test]
	public void CardLayoutsTellTheirCover() {
		// Read a gallery whose cards show a files property, and a board whose cards show the page's cover.
		var gallery = (GalleryViewConfiguration)Read(
			"""
			{ "object": "view", "id": "view-1", "type": "gallery", "configuration": {
				"type": "gallery", "cover": { "type": "property", "property_id": "f%3Ag" }, "cover_size": "large", "cover_aspect": "contain", "card_layout": "compact",
				"properties": [ { "property_id": "title", "visible": true, "card_property_width_mode": "full_line" } ] } }
			"""
		).Configuration;
		var board = (BoardViewConfiguration)Read(
			"""
			{ "object": "view", "id": "view-2", "type": "board", "configuration": {
				"type": "board", "cover": { "type": "page_cover" }, "cover_size": "small", "cover_aspect": "cover",
				"group_by": { "type": "select", "property_id": "s%3At", "sort": { "type": "ascending" } },
				"sub_group_by": { "type": "person", "property_id": "o%3Aw" } } }
			"""
		).Configuration;

		// The gallery's cards show the property's image whole, on large compact cards.
		Assert.That(gallery.Cover.Type, Is.EqualTo("property"));
		Assert.That(gallery.Cover.PropertyId, Is.EqualTo("f%3Ag"));
		Assert.That(gallery.CoverSize, Is.EqualTo("large"));
		Assert.That(gallery.CoverAspect, Is.EqualTo("contain"));
		Assert.That(gallery.CardLayout, Is.EqualTo("compact"));
		Assert.That(gallery.Properties.Single().CardPropertyWidthMode, Is.EqualTo("full_line"));

		// The board's cards show the page's cover, and its columns and rows are named.
		Assert.That(board.Cover.Type, Is.EqualTo("page_cover"));
		Assert.That(board.CoverSize, Is.EqualTo("small"));
		Assert.That(board.GroupBy.PropertyId, Is.EqualTo("s%3At"));
		Assert.That(board.GroupBy.Sort.Type, Is.EqualTo("ascending"));
		Assert.That(board.SubGroupBy.Type, Is.EqualTo("person"));
	}

	/// <summary>A calendar and a timeline tell which date properties place a page, and a timeline its zoom.</summary>
	[Test]
	public void DateLayoutsTellTheirDateProperties() {
		// Read a calendar of weeks without weekends, and a timeline of quarters with an end date and a table beside it.
		var calendar = (CalendarViewConfiguration)Read(
			"""
			{ "object": "view", "id": "view-1", "type": "calendar", "configuration": {
				"type": "calendar", "date_property_id": "d%3Ae", "date_property_name": "Due", "view_range": "week", "show_weekends": false } }
			"""
		).Configuration;
		var timeline = (TimelineViewConfiguration)Read(
			"""
			{ "object": "view", "id": "view-2", "type": "timeline", "configuration": {
				"type": "timeline", "date_property_id": "s%3At", "date_property_name": "Start", "end_date_property_id": "e%3An", "end_date_property_name": "End",
				"show_table": true, "table_properties": [ { "property_id": "title", "visible": true, "width": 240 } ],
				"preference": { "zoom_level": "quarter", "center_timestamp": 1796083200000 },
				"arrows_by": { "property_id": "b%3Al" }, "color_by": true } }
			"""
		).Configuration;

		// The calendar names its date and its range.
		Assert.That(calendar.DatePropertyId, Is.EqualTo("d%3Ae"));
		Assert.That(calendar.DatePropertyName, Is.EqualTo("Due"));
		Assert.That(calendar.ViewRange, Is.EqualTo("week"));
		Assert.That(calendar.ShowWeekends, Is.False);

		// The timeline names both dates, its table, its zoom and its arrows.
		Assert.That(timeline.DatePropertyName, Is.EqualTo("Start"));
		Assert.That(timeline.EndDatePropertyName, Is.EqualTo("End"));
		Assert.That(timeline.ShowTable, Is.True);
		Assert.That(timeline.TableProperties.Single().Width, Is.EqualTo(240));
		Assert.That(timeline.Preference.ZoomLevel, Is.EqualTo("quarter"));
		Assert.That(timeline.Preference.CenterTimestamp, Is.EqualTo(1796083200000));
		Assert.That(timeline.ArrowsBy.PropertyId, Is.EqualTo("b%3Al"));
		Assert.That(timeline.ColorBy, Is.True);
	}

	/// <summary>A chart tells what it counts for which categories, and a dashboard the views in its rows.</summary>
	[Test]
	public void ChartsAndDashboardsTellTheirFigures() {
		// Read a stacked column chart of sums, and a dashboard with one row of two widgets.
		var chart = (ChartViewConfiguration)Read(
			"""
			{ "object": "view", "id": "view-1", "type": "chart", "configuration": {
				"type": "chart", "chart_type": "column",
				"x_axis": { "type": "date", "property_id": "d%3Ae", "group_by": "month", "start_day_of_week": 1 },
				"y_axis": { "aggregator": "sum", "property_id": "h%3Ar" },
				"stack_by": { "type": "select", "property_id": "s%3At" },
				"sort": "x_ascending", "color_theme": "colorful", "height": "large", "legend_position": "side", "show_data_labels": true,
				"axis_labels": "both", "grid_lines": "horizontal", "y_axis_min": 0, "y_axis_max": 120.5, "group_style": "side_by_side",
				"reference_lines": [ { "id": "line-1", "value": 80, "label": "Target", "color": "red", "dash_style": "dash" } ],
				"caption": "Hours by month" } }
			"""
		).Configuration;
		var dashboard = (DashboardViewConfiguration)Read(
			"""
			{ "object": "view", "id": "view-2", "type": "dashboard", "configuration": {
				"type": "dashboard", "rows": [ { "id": "row-1", "height": 360, "widgets": [
					{ "id": "widget-1", "view_id": "view-3", "width": 8, "row_index": 0 },
					{ "id": "widget-2", "view_id": "view-4", "width": 4, "row_index": 0 } ] } ] } }
			"""
		).Configuration;

		// The chart's axes, stacking and presentation are read.
		Assert.That(chart.ChartType, Is.EqualTo("column"));
		Assert.That((string)chart.XAxis.GroupBy, Is.EqualTo("month"));
		Assert.That(chart.XAxis.StartDayOfWeek, Is.EqualTo(1));
		Assert.That(chart.YAxis.Aggregator, Is.EqualTo("sum"));
		Assert.That(chart.YAxis.PropertyId, Is.EqualTo("h%3Ar"));
		Assert.That(chart.StackBy.Type, Is.EqualTo("select"));
		Assert.That(chart.GroupStyle, Is.EqualTo("side_by_side"));
		Assert.That(chart.YAxisMin, Is.Zero);
		Assert.That(chart.YAxisMax, Is.EqualTo(120.5));
		Assert.That(chart.ReferenceLines.Single().Label, Is.EqualTo("Target"));
		Assert.That(chart.ReferenceLines.Single().Value, Is.EqualTo(80));
		Assert.That(chart.Caption, Is.EqualTo("Hours by month"));

		// The dashboard's row holds its two widgets from left to right, with their share of the row's twelve columns.
		var row = dashboard.Rows.Single();
		Assert.That(row.Height, Is.EqualTo(360));
		Assert.That(row.Widgets.Select(widget => widget.ViewId), Is.EqualTo(new[] { "view-3", "view-4" }));
		Assert.That(row.Widgets.Select(widget => widget.Width), Is.EqualTo(new int?[] { 8, 4 }));
	}

	/// <summary>A view without a configuration, such as a reference in a list, is read with none.</summary>
	[Test]
	public void AViewWithoutAConfigurationIsReadWithNone() {
		// Read a view that names only itself.
		var view = Read("""{ "object": "view", "id": "view-1", "type": "table", "configuration": null }""");

		// The view is read, and it has no configuration, filter or sorts.
		Assert.That(view.Id, Is.EqualTo("view-1"));
		Assert.That(view.Configuration, Is.Null);
		Assert.That(view.Filter, Is.Null);
		Assert.That(view.Sorts, Is.Null);
	}

	/// <summary>Reads a view as the client reads a reply.</summary>
	/// <param name="json">The view as Notion writes it.</param>
	private static View Read(string json) {
		// The client's own settings read the reply, so that the test reads what a call would.
		using var client = new ScriptedNotionClient();
		return JsonConvert.DeserializeObject<View>(json, client.SerializerSettings);
	}
}
