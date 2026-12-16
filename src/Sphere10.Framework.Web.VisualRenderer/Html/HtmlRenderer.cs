// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.VisualRenderer;

public partial class HtmlRenderer : RecursiveRendererBase<HtmlRenderResult> {

	private const string _mermaidRuntimeMarker = "<!--sphere10-mermaid-runtime-->";

	/// <summary>
	/// The tokens that templates name for content with an authored size or position. They are empty for every other content, so a
	/// template renders such content as it did before it named them.
	/// </summary>
	private static readonly string[] _optionalTokens = [
		"figure_attributes", "image_attributes", "frame_attributes", "cover_position", "cell_attributes", "database_attributes", "row_attributes"
	];

	private readonly ThemeCatalog _themes;

	private int _toggleCount;

	/// <summary>Whether the values being rendered are those of a database view, which shows them small enough for a card or a list line.</summary>
	private bool _compactValues;

	/// <summary>The identifier of the database view being rendered, which the identifiers of its rows start with.</summary>
	private string _viewAnchor;

	/// <summary>The number of rows rendered inside database views so far, which tells the occurrences of one row apart.</summary>
	private int _viewRowCount;

	private ThemeCatalog _snapshot = null;

	private ThemeSession _theme = null;

	private Dictionary<string, object> _tokens = null;

	private Dictionary<string, ThemeSession> _sessions = null;

	private Dictionary<string, RenderAsset> _assets = null;

	public HtmlRenderer(ThemeCatalog themes = null) {
		_themes = themes ?? new ThemeCatalog();
	}

	protected bool SuppressFormatting { get; private set; }

	protected override void OnRenderingContextCreated() {
		_toggleCount = 0;
		_compactValues = false;
		_viewAnchor = null;
		_viewRowCount = 0;
		_snapshot = _themes.CreateSnapshot();
		_tokens = new Dictionary<string, object>(StringComparer.Ordinal);
		foreach (var token in _optionalTokens)
			_tokens[token] = string.Empty;
		_sessions = new Dictionary<string, ThemeSession>(StringComparer.Ordinal);
		_assets = new Dictionary<string, RenderAsset>(StringComparer.Ordinal);
		SuppressFormatting = false;
		_theme = LoadThemes(RenderingContext.Options.Themes);
	}

	protected override HtmlRenderResult RenderDocument(DocumentBlock document, RenderOptions options) {
		var html = Render((VisualNode)document);
		html = ResolveRuntime(html, _mermaidRuntimeMarker, ".mermaid", "mermaid_runtime");
		html = ResolveRuntime(html, FormsRuntimeMarker, ".forms", "forms_runtime");
		if (document.RenderFrame)
			html = AddDocumentHeaderAndFooter(html, options.DocumentHeader, options.DocumentFooter);
		return new HtmlRenderResult(html, _assets.Values.OrderBy(asset => asset.RelativePath, StringComparer.Ordinal).ToArray()) {
			SuppressFormatting = SuppressFormatting
		};
	}

	protected override string Merge(IEnumerable<string> outputs)
		=> string.Concat(outputs);

	#region Values

	protected override string Render(Date date)
		=> VisualFormatting.Date(date);

	protected override string Render(DateTimeOffset? date)
		=> date?.ToString("yyyy-MM-dd HH:mm zzz", CultureInfo.InvariantCulture) ?? "Empty";

	protected override string Render(bool? value)
		=> value == null ? string.Empty : value.Value ? "[X]" : "[ ]";

	protected override string Render(double? value)
		=> value?.ToString("G", CultureInfo.InvariantCulture) ?? string.Empty;

	protected override string Render(string value)
		=> Encode(value, true, false, true);

	#endregion

	#region Users

	protected override string Render(Person person)
		=> RenderEmailLink(person.Name, person.Email ?? string.Empty);

	protected virtual string RenderEmailLink(string name, string email) {
		var mailTo = "mailto:" + email;
		var encodedEmail = Convert.ToBase64String(Encoding.UTF8.GetBytes(mailTo));
		return RenderTemplate(
			"user",
			new RenderTokens {
				["name"] = Render(name),
				["mailto"] = Encode(mailTo, true, false, false),
				["base64_mailto_string_exp"] = string.Join(" + ", encodedEmail.Select(character => "'" + character + "'"))
			}
		);
	}

	#endregion

	#region Database

	protected override string Render(DatabaseBlock database) {
		// A database without views stays the one table of every column and row.
		if (database.Views.Length > 0)
			return RenderDatabaseViews(database);
		return RenderTemplate(
			"database",
			new RenderTokens(database) {
				["header"] = Merge(database.Columns.Select(column => RenderTemplate(
					"database_header_cell",
					new RenderTokens {
						["contents"] = Render(column.Label),
						["property_name"] = Render(column.Label),
						["property_type"] = Render(column.Type)
					}
				))),
				["contents"] = Merge(database.Rows.Select(row => RenderTemplate(
					"database_row",
					new RenderTokens(row.Metadata) {
						["contents"] = Merge(database.Columns.Select((column, index) => RenderTemplate(
							"database_row_cell",
							new RenderTokens {
								["contents"] = index >= row.Cells.Length || row.Cells[index] is null or EmptyValue
									? string.Empty
									: RenderTemplate(
										"property_value",
										new RenderTokens {
											["contents"] = Render(row.Cells[index])
										}
									)
							}
						)))
					}
				)))
			}
		);
	}

	protected override string Render(EmptyValue value) => string.Empty;

	protected override string Render(TextValue value) => Render(value.Text);

	protected override string Render(NumberValue value) => value.Number != null && !string.IsNullOrEmpty(value.Text) ? Render(value.Text) : Render(value.Number);

	protected override string Render(BooleanValue value)
		=> value.Boolean == null ? string.Empty : _compactValues ? RenderTemplate(
					"database_checkbox",
					new RenderTokens {
						["checked"] = value.Boolean.Value ? "checked" : string.Empty
					}
				) : RenderTemplate(
					"to_do",
					new RenderTokens {
						["text"] = string.Empty,
						["checked"] = value.Boolean.Value ? "checked" : string.Empty,
						["color"] = "default",
						["children"] = string.Empty
					}
				);

	protected override string Render(DateValue value) => _compactValues ? RenderViewDate(value.Date) : Render(value.Date);

	/// <summary>
	/// Renders a date of a database view as Notion writes it: the month by its name, the hour of a date that has a time, and an arrow
	/// between the two ends of a range.
	/// </summary>
	/// <param name="date">The date, or null.</param>
	protected virtual string RenderViewDate(Date date) {
		if (date?.Start is not { } start)
			return string.Empty;
		var format = date.IncludeTime ? "MMMM d, yyyy h:mm tt" : "MMMM d, yyyy";
		var text = start.ToString(format, CultureInfo.InvariantCulture);
		return Render(date.End is { } end ? text + " \u2192 " + end.ToString(format, CultureInfo.InvariantCulture) : text);
	}

	protected override string Render(PeopleValue value)
		=> _compactValues ? value.People.Select(Render).ToDelimittedString(", ") : Merge(value.People.Select(Render));

	protected override string Render(FilesValue value)
		=> _compactValues ? Merge(value.Files.Select(RenderCompactFile)) : Merge(value.Files.Select(file => Render((VisualNode)file)));

	/// <summary>Renders a file of a database view: an image as a thumbnail, and any other file as a link that names it.</summary>
	/// <param name="file">The file.</param>
	protected virtual string RenderCompactFile(MediaBlock file) {
		// A file whose address a link must not follow is named without a link.
		var url = GetFileUrl(file, out var filename);
		var name = Render(filename.IsNullOrWhiteSpace() ? file.Url : filename);
		if (!Tools.Url.IsNavigable(file.Url))
			return name;
		return file.Type == MediaType.Image
			? RenderTemplate("database_thumbnail", new RenderTokens { ["url"] = url, ["alt_text"] = Encode(file.AltText, true, false, false) })
			: RenderTemplate("database_file", new RenderTokens { ["url"] = url, ["filename"] = name });
	}

	protected override string Render(ChoiceValue value)
		=> Merge(value.Choices.Select(choice => RenderTemplate(
			"text_badge",
			new RenderTokens {
				["text"] = Render(choice.Label),
				["color"] = ToColorString(choice.Color)
			}
		)));

	protected override string Render(ReferenceValue value)
		=> _compactValues
			? value.References.Select(reference => RenderReference(reference, true)).ToDelimittedString(", ")
			: Merge(value.References.Select(reference => RenderReference(reference, !value.IsBlock)));

	protected override string Render(LinkValue value) => value.Url == null ? Render(value.Label) : RenderLink(value.Url, Render(value.Label), string.Empty, string.Empty);

	protected override string Render(CompoundValue value)
		=> _compactValues
			? value.Values.Where(item => !IsEmpty(item)).Select(Render).ToDelimittedString(", ")
			: Merge(value.Values.Select(Render));

	protected override string Render(ComputedValue value) => Render(value.Value);

	/// <summary>Renders a place as its name and address. The coordinates go to the template for whatever shows the place on a map.</summary>
	/// <param name="value">The place.</param>
	protected override string Render(PlaceValue value)
		=> RenderTemplate(
			"place",
			new RenderTokens {
				["name"] = Render(value.Name),
				["address"] = Render(value.Address),
				["latitude"] = Render(value.Latitude),
				["longitude"] = Render(value.Longitude)
			}
		);

	protected override string Render(UnsupportedValue value)
		=> RenderTemplate("unsupported", new RenderTokens { ["json"] = Encode(value.Diagnostic ?? value.Text, true, false, false), ["text"] = Render(value.Text) });

	#endregion

	#region Database views

	/// <summary>
	/// Renders a database through its views: a title line when the database has a name or an icon, then one panel for each view that is
	/// not a widget of a dashboard. Several panels are the tabs of one strip, and the first is the one shown. A single view has no strip,
	/// and shows its name only under a title.
	/// </summary>
	/// <param name="database">The database.</param>
	protected virtual string RenderDatabaseViews(DatabaseBlock database) {
		// The values inside a view are shown small enough for a card or a list line, whatever surrounds the database.
		var surroundingValues = _compactValues;
		_compactValues = true;
		try {
			// The title line is there when the database has something to show in it.
			var anchor = RenderingContext.GetAnchor(database);
			var views = database.Views.Where(view => !view.IsWidget).ToArray();
			var title = database.Title.IsNullOrWhiteSpace() && database.Icon == null
				? string.Empty
				: RenderTemplate("database_title", new RenderTokens { ["icon"] = Render(database.Icon), ["text"] = Render(database.Title) });

			// Each panel has an identifier of its own, which the tab strip and a link into the page find it by.
			return RenderTemplate(
				"database_views",
				new RenderTokens(database) {
					["title"] = title,
					["tabs_attribute"] = views.Length > 1 ? " data-ln-tabs" : string.Empty,
					["contents"] = views.Length == 0 ? RenderTemplate("database_empty") : Merge(views.Select((view, index) => RenderTemplate(
						"database_view",
						new RenderTokens {
							["view_id"] = Encode($"{anchor}-view-{index + 1}", true, false, false),
							["view_key"] = Encode(view.Key, true, false, false),
							["layout"] = view.Layout.ToString().ToLowerInvariant(),
							["label"] = views.Length > 1 || title.Length > 0
								? RenderTemplate(
									"database_view_label",
									new RenderTokens { ["name"] = Render(view.Name), ["layout"] = view.Layout.ToString().ToLowerInvariant() }
								)
								: string.Empty,
							["contents"] = RenderDatabaseView(database, view, $"{anchor}-view-{index + 1}")
						}
					)))
				}
			);
		} finally {
			_compactValues = surroundingValues;
		}
	}

	/// <summary>Renders what one view of a database shows, in the layout of the view. A dashboard calls it for each view it places.</summary>
	/// <param name="database">The database.</param>
	/// <param name="view">The view.</param>
	/// <param name="anchor">An identifier for this occurrence of the view, unique in the document.</param>
	protected virtual string RenderDatabaseView(DatabaseBlock database, DatabaseView view, string anchor) {
		// The rows of the view are identified under the view, because several views show the same row.
		var content = new DatabaseViewContent(database, view);
		var surroundingAnchor = _viewAnchor;
		_viewAnchor = anchor;
		try {
			return view.Layout switch {
				DatabaseViewLayout.Table => RenderTableView(content, anchor),
				DatabaseViewLayout.Board => RenderBoardView(content),
				DatabaseViewLayout.Gallery => RenderGalleryView(content),
				DatabaseViewLayout.Calendar => RenderCalendarView(content),
				DatabaseViewLayout.Timeline => RenderTimelineView(content),
				DatabaseViewLayout.Chart => RenderChartView(content),
				DatabaseViewLayout.Map => RenderMapView(content),
				DatabaseViewLayout.Form => RenderFormView(content),
				DatabaseViewLayout.Dashboard => RenderDashboardView(content, anchor),
				_ => RenderListView(content)
			};
		} finally {
			_viewAnchor = surroundingAnchor;
		}
	}

	/// <summary>
	/// Renders a table view: the columns of the view in its order, with their authored widths. A view without groups is the sortable
	/// table of a database without views, and a grouped view is one table with a section and a heading for each group.
	/// </summary>
	/// <param name="content">What the view shows.</param>
	/// <param name="anchor">An identifier for this occurrence of the view, unique in the document.</param>
	protected virtual string RenderTableView(DatabaseViewContent content, string anchor) {
		if (content.Rows.Length == 0 || content.Columns.Length == 0)
			return RenderTemplate("database_empty");

		// A column keeps its authored width, and the table cuts the text of a cell off there unless the view or the column wraps it.
		var header = Merge(content.Columns.Select(column => RenderTemplate(
			"database_header_cell",
			new RenderTokens {
				["contents"] = Render(column.Definition.Label),
				["property_name"] = Render(column.Definition.Label),
				["property_type"] = Render(column.Definition.Type),
				// The type of the property lets the stylesheet draw its sign beside the name.
				["cell_attributes"] = $" data-ln-property-type=\"{Encode(column.Definition.Type, true, false, false)}\"" + (column.Width > 0
					? string.Create(CultureInfo.InvariantCulture, $" style=\"width:{column.Width}px;min-width:{column.Width}px\"")
					: string.Empty)
			}
		)));
		var attributes = " data-ln-database-view" + (content.View.WrapCells ? string.Empty : " data-ln-nowrap");

		// Without groups the table is the one of a database without views, under the identifier of this view.
		if (content.Groups.Length == 0)
			return RenderTemplate(
				"database",
				new RenderTokens(RenderTokens.ExtractTokens(content.Database)) {
					["object_id"] = Encode(anchor + "-table", true, false, false),
					["database_attributes"] = attributes,
					["header"] = header,
					["contents"] = RenderTableRows(content, content.Rows)
				}
			);

		// The groups are sections of one table, so their columns stay aligned.
		return RenderTemplate(
			"database_table",
			new RenderTokens {
				["database_attributes"] = attributes,
				["header"] = header,
				["contents"] = Merge(content.Groups.Select(group => RenderTemplate(
					"database_table_group",
					new RenderTokens {
						["column_count"] = content.Columns.Length,
						["heading"] = RenderBadge(group.Definition.Label, group.Definition.Color),
						["count"] = group.Rows.Length,
						["contents"] = RenderTableRows(content, group.Rows)
					}
				)))
			}
		);
	}

	/// <summary>Renders rows of a table view, each with a cell for every column the view shows.</summary>
	/// <param name="content">What the view shows.</param>
	/// <param name="rows">The rows to render.</param>
	protected virtual string RenderTableRows(DatabaseViewContent content, IEnumerable<DatabaseRow> rows)
		=> Merge(rows.Select(row => RenderTemplate(
			"database_row",
			new RenderTokens(GetRowTokens(row)) {
				["contents"] = Merge(content.Columns.Select(column => RenderTemplate(
					"database_row_cell",
					new RenderTokens {
						// A date is written by the name of its month, so the cell carries the instant that a sort of the column goes by.
						["cell_attributes"] = $" data-ln-property-type=\"{Encode(column.Definition.Type, true, false, false)}\"" +
							(FindValue<DateValue>(content.GetCell(row, column))?.Date?.Start is { } start
								? string.Create(CultureInfo.InvariantCulture, $" data-order=\"{start.UtcDateTime:yyyy-MM-dd'T'HH:mm:ss}\"")
								: string.Empty) +
							(column.Wrap ? " data-ln-wrap" : string.Empty) +
							(column.Width > 0 ? string.Create(CultureInfo.InvariantCulture, $" style=\"max-width:{column.Width}px\"") : string.Empty),
						["contents"] = IsEmpty(content.GetCell(row, column))
							? string.Empty
							: RenderTemplate("property_value", new RenderTokens { ["contents"] = Render(content.GetCell(row, column)) })
					}
				)))
			}
		)));

	/// <summary>Renders a list view: one line for each row, under the heading of its group when the view is grouped.</summary>
	/// <param name="content">What the view shows.</param>
	protected virtual string RenderListView(DatabaseViewContent content)
		=> content.Rows.Length == 0
			? RenderTemplate("database_empty")
			: content.Groups.Length == 0
				? RenderList(content, content.Rows, null)
				: Merge(content.Groups.Select(group => RenderGroup(group, RenderList(content, group.Rows, null))));

	/// <summary>Renders a gallery view: a grid of cards, under the heading of each group when the view is grouped.</summary>
	/// <param name="content">What the view shows.</param>
	protected virtual string RenderGalleryView(DatabaseViewContent content)
		=> content.Rows.Length == 0
			? RenderTemplate("database_empty")
			: content.Groups.Length == 0
				? RenderGallery(content, content.Rows)
				: Merge(content.Groups.Select(group => RenderGroup(group, RenderGallery(content, group.Rows))));

	/// <summary>Renders a board view: a column of cards for each group, side by side. A board without groups is a gallery.</summary>
	/// <param name="content">What the view shows.</param>
	protected virtual string RenderBoardView(DatabaseViewContent content)
		=> content.Groups.Length == 0
			? RenderGalleryView(content)
			: RenderTemplate(
				"database_board",
				new RenderTokens {
					["contents"] = Merge(content.Groups.Select(group => RenderTemplate(
						"database_board_column",
						new RenderTokens {
							["heading"] = RenderBadge(group.Definition.Label, group.Definition.Color),
							["count"] = group.Rows.Length,
							["contents"] = RenderCards(content, group.Rows)
						}
					)))
				}
			);

	/// <summary>
	/// Renders a calendar view: the rows that have a date in the view's date column, as data for the calendar that the page's script
	/// draws and as a list that a page without scripts shows. A view with no such row is a list of its rows.
	/// </summary>
	/// <param name="content">What the view shows.</param>
	protected virtual string RenderCalendarView(DatabaseViewContent content) {
		// A row without a date has no day to stand on.
		var column = content.FindColumn(content.View.DateColumn);
		var events = column == null
			? []
			: content.Rows
				.Select(row => (Row: row, Date: FindValue<DateValue>(content.GetCell(row, column))?.Date))
				.Where(item => item.Date?.Start != null)
				.ToArray();
		if (events.Length == 0)
			return RenderListView(content);

		// A calendar takes the end of a whole-day event as the day after its last day.
		var data = new JsonObject {
			["week"] = content.View.WeekCalendar,
			["weekends"] = content.View.ShowWeekends,
			["events"] = new JsonArray(events.Select(item => (JsonNode)new JsonObject {
				["title"] = item.Row.Title,
				["url"] = ToLinkUrl(item.Row.Url),
				["start"] = FormatScriptDate(item.Date.Start.Value, item.Date.IncludeTime),
				["end"] = item.Date.End == null
					? null
					: FormatScriptDate(item.Date.IncludeTime ? item.Date.End.Value : item.Date.End.Value.AddDays(1), item.Date.IncludeTime),
				["allDay"] = !item.Date.IncludeTime
			}).ToArray())
		};
		return RenderTemplate(
			"database_calendar",
			new RenderTokens {
				["data"] = data.ToJsonString(),
				["contents"] = RenderList(content, events.Select(item => item.Row), column)
			}
		);
	}

	/// <summary>
	/// Renders a timeline view: a bar for each row from its start date to its end date, as data for the chart that the page's script
	/// draws and as a list that a page without scripts shows. A view with no dated row is a list of its rows.
	/// </summary>
	/// <param name="content">What the view shows.</param>
	protected virtual string RenderTimelineView(DatabaseViewContent content) {
		// The bars keep the order of the view, group after group. A view without groups is one group without a heading.
		var view = content.View;
		var start = content.FindColumn(view.DateColumn);
		var end = content.FindColumn(view.EndDateColumn);
		var bars = (content.Groups.Length == 0 ? [new DatabaseViewContent.Group(null, content.Rows)] : content.Groups)
			.SelectMany(group => group.Rows.Select(row => (Group: group, Row: row, Bar: FindTimelineBar(content, row, start, end))))
			.Where(item => item.Bar != null)
			.ToArray();
		if (bars.Length == 0)
			return RenderListView(content);

		// A scale of hours needs the time of day, and every other scale takes whole days.
		var withTime = view.TimelineScale == DatabaseTimelineScale.Hours;
		var data = new JsonObject {
			["scale"] = view.TimelineScale.ToString().ToLowerInvariant(),
			["timed"] = withTime,
			["tasks"] = new JsonArray(bars.Select(item => (JsonNode)new JsonObject {
				["name"] = item.Row.Title,
				["url"] = ToLinkUrl(item.Row.Url),
				["start"] = FormatScriptDate(item.Bar.Value.Start, withTime),
				["end"] = FormatScriptDate(item.Bar.Value.End, withTime),
				["group"] = item.Group.Definition?.Label,
				["color"] = item.Group.Definition == null ? null : ToColorString(item.Group.Definition.Color)
			}).ToArray())
		};

		// The headings of the groups are the legend of the chart, and the sections of the list.
		var groups = content.Groups.Where(group => bars.Any(item => ReferenceEquals(item.Group, group))).ToArray();
		return RenderTemplate(
			"database_timeline",
			new RenderTokens {
				["data"] = data.ToJsonString(),
				["legend"] = Merge(groups.Select(group => RenderBadge(group.Definition.Label, group.Definition.Color))),
				["contents"] = groups.Length == 0
					? RenderList(content, bars.Select(item => item.Row), start)
					: Merge(
						groups.Select(group => (Group: group, Rows: bars.Where(item => ReferenceEquals(item.Group, group)).Select(item => item.Row)))
							.Select(item => RenderGroup(item.Group, RenderList(content, item.Rows, start)))
					)
			}
		);
	}

	/// <summary>
	/// Renders a chart view. A single figure is plain markup. Any other chart is data for the chart that the page's script draws, and a
	/// table of the same figures that a page without scripts shows.
	/// </summary>
	/// <param name="content">What the view shows.</param>
	protected virtual string RenderChartView(DatabaseViewContent content) {
		// A chart without figures has nothing to draw.
		var chart = content.View.Chart;
		if (chart == null)
			return RenderTemplate("database_empty");
		if (chart.Type == DatabaseChartType.Number)
			return RenderTemplate("database_chart_number", new RenderTokens { ["figure"] = Render(chart.Figure), ["caption"] = Render(chart.Caption) });
		if (chart.Categories.Length == 0 || chart.Series.Length == 0)
			return RenderTemplate("database_empty");

		// The script only draws: every figure is already counted. A figure that is not a finite number is a missing one, since JSON has
		// no way to write it.
		var data = new JsonObject {
			["type"] = chart.Type.ToString().ToLowerInvariant(),
			["categories"] = new JsonArray(chart.Categories.Select(category => (JsonNode)category).ToArray()),
			["series"] = new JsonArray(chart.Series.Select(series => (JsonNode)new JsonObject {
				["label"] = series.Label,
				["color"] = series.Color == Color.Default ? null : ToColorString(series.Color),
				["values"] = new JsonArray(series.Values.Select(value => (JsonNode)ToFinite(value)).ToArray())
			}).ToArray()),
			["categoryTitle"] = chart.CategoryAxisTitle,
			["valueTitle"] = chart.ValueAxisTitle,
			["stacked"] = chart.Stacked,
			["smooth"] = chart.Smooth,
			["fill"] = chart.FillArea,
			["labels"] = chart.ShowDataLabels,
			["legend"] = chart.ShowLegend,
			["minimum"] = ToFinite(chart.ValueAxisMinimum),
			["maximum"] = ToFinite(chart.ValueAxisMaximum)
		};

		// The same figures as a table, with a row for each category and a column for each series.
		var table = new TableBlock {
			ColumnCount = chart.Series.Length + 1,
			FirstRowIsHeader = true,
			FirstColumnIsHeader = true,
			Rows = [
				new TableRowBlock { Cells = [CreateTableCell(chart.CategoryAxisTitle), .. chart.Series.Select(series => CreateTableCell(series.Label))] },
				.. chart.Categories.Select((category, index) => new TableRowBlock {
					Cells = [
						CreateTableCell(category),
						.. chart.Series.Select(series => CreateTableCell(index < series.Values.Length ? Render(series.Values[index]) : string.Empty))
					]
				})
			]
		};
		return RenderTemplate(
			"database_chart",
			new RenderTokens {
				["data"] = data.ToJsonString(),
				["canvas_attributes"] = chart.Height > 0 ? string.Create(CultureInfo.InvariantCulture, $" style=\"height:{chart.Height}px\"") : string.Empty,
				["caption"] = Render(chart.Caption),
				["caption_text"] = Encode(chart.Caption, true, false, false),
				["contents"] = Render((VisualNode)table)
			}
		);
	}

	/// <summary>
	/// Renders a map view: the rows that have a place in the view's place column, as data for the map that the page's script draws
	/// and as a list of the places, which is all that a page without scripts or without the web shows. A view with no such row is a list
	/// of its rows.
	/// </summary>
	/// <param name="content">What the view shows.</param>
	protected virtual string RenderMapView(DatabaseViewContent content) {
		// A row without a place is not on the map.
		var column = content.FindColumn(content.View.PlaceColumn);
		var places = column == null
			? []
			: content.Rows
				.Select(row => (Row: row, Place: FindValue<PlaceValue>(content.GetCell(row, column))))
				.Where(item => item.Place != null)
				.ToArray();
		if (places.Length == 0)
			return RenderListView(content);

		// Only a place with coordinates gets a marker, because nothing here looks an address up.
		var data = new JsonObject {
			["places"] = new JsonArray(places
				.Where(item => ToFinite(item.Place.Latitude) != null && ToFinite(item.Place.Longitude) != null)
				.Select(item => (JsonNode)new JsonObject {
					["title"] = item.Row.Title,
					["url"] = ToLinkUrl(item.Row.Url),
					["name"] = item.Place.Name,
					["address"] = item.Place.Address,
					["latitude"] = item.Place.Latitude,
					["longitude"] = item.Place.Longitude
				})
				.ToArray())
		};
		return RenderTemplate(
			"database_map",
			new RenderTokens {
				["data"] = data.ToJsonString(),
				["contents"] = RenderList(content, places.Select(item => item.Row), column)
			}
		);
	}

	/// <summary>
	/// Renders a form view as the form looks, with a disabled field for each column. A rendered page cannot take an answer, so the form
	/// says so and links to where it can be filled in.
	/// </summary>
	/// <param name="content">What the view shows.</param>
	protected virtual string RenderFormView(DatabaseViewContent content)
		=> content.Columns.Length == 0
			? RenderTemplate("database_empty")
			: RenderTemplate(
				"database_form",
				new RenderTokens {
					["link"] = ToLinkUrl(content.View.Url) is { } address ? RenderLink(address, Render("Open the form"), string.Empty, string.Empty) : string.Empty,
					["contents"] = Merge(content.Columns.Select(column => RenderTemplate(
						"database_form_field",
						new RenderTokens {
							["label"] = Render(column.Definition.Label),
							["property_type"] = Render(column.Definition.Type),
							["input_type"] = column.Definition.Type?.ToLowerInvariant() switch {
								"number" => "number",
								"date" => "date",
								"checkbox" => "checkbox",
								"email" => "email",
								"url" => "url",
								"phone" or "phone_number" => "tel",
								_ => "text"
							}
						}
					)))
				}
			);

	/// <summary>
	/// Renders a dashboard view: rows of twelve columns, each widget another view of the same database rendered in its place. A
	/// dashboard does not place a dashboard, which could place it in turn.
	/// </summary>
	/// <param name="content">What the view shows.</param>
	/// <param name="anchor">An identifier for this occurrence of the view, unique in the document.</param>
	protected virtual string RenderDashboardView(DatabaseViewContent content, string anchor) {
		// A widget that names no view of the database is left out, and so is a row that is left without widgets.
		var database = content.Database;
		var rows = content.View.Dashboard
			.Select((row, rowIndex) => (
				Row: row,
				Index: rowIndex,
				Widgets: row.Widgets
					.Select((widget, index) => (
						Widget: widget,
						Index: index,
						View: widget.View.IsNullOrWhiteSpace()
							? null
							: database.Views.FirstOrDefault(view => view.Key == widget.View && view.Layout != DatabaseViewLayout.Dashboard)
					))
					.Where(item => item.View != null)
					.ToArray()
			))
			.Select(row => (row.Row, row.Index, row.Widgets, Spans: ShareDashboardRow(row.Widgets.Select(item => item.Widget.Width).ToArray())))
			.Where(row => row.Widgets.Length > 0)
			.ToArray();
		if (rows.Length == 0)
			return RenderTemplate("database_empty");

		// A widget without a width shares what the sized widgets of its row leave.
		return RenderTemplate(
			"database_dashboard",
			new RenderTokens {
				["contents"] = Merge(rows.Select(row => RenderTemplate(
					"database_dashboard_row",
					new RenderTokens {
						["row_attributes"] = row.Row.Height > 0
							? string.Create(CultureInfo.InvariantCulture, $" style=\"--ln-dashboard-row-height:{row.Row.Height}px\"")
							: string.Empty,
						["contents"] = Merge(row.Widgets.Select((item, place) => RenderTemplate(
							"database_widget",
							new RenderTokens {
								["span"] = row.Spans[place],
								["layout"] = item.View.Layout.ToString().ToLowerInvariant(),
								["name"] = Render(item.View.Name),
								["contents"] = RenderDatabaseView(database, item.View, $"{anchor}-{row.Index + 1}-{item.Index + 1}")
							}
						)))
					}
				)))
			}
		);
	}

	/// <summary>Renders the heading of a group of a view, with the number of its rows, over what the group shows.</summary>
	/// <param name="group">The group.</param>
	/// <param name="contents">The rendered rows of the group.</param>
	protected virtual string RenderGroup(DatabaseViewContent.Group group, string contents)
		=> RenderTemplate(
			"database_group",
			new RenderTokens {
				["heading"] = RenderBadge(group.Definition.Label, group.Definition.Color),
				["count"] = group.Rows.Length,
				["contents"] = contents
			}
		);

	/// <summary>Renders rows as the lines of a list: the icon and title of each row, linked to its page, then its properties.</summary>
	/// <param name="content">What the view shows.</param>
	/// <param name="rows">The rows to render.</param>
	/// <param name="lead">The column whose value starts each line, such as the date of a calendar's rows, or null.</param>
	protected virtual string RenderList(DatabaseViewContent content, IEnumerable<DatabaseRow> rows, DatabaseViewContent.Column lead)
		=> RenderTemplate(
			"database_list",
			new RenderTokens {
				["contents"] = Merge(rows.Select(row => RenderTemplate(
					"database_list_item",
					new RenderTokens(GetRowTokens(row)) {
						["url"] = Encode(row.Url, true, false, false),
						["icon"] = Render(row.Icon),
						["title"] = RenderRowTitle(row),
						["lead"] = lead == null ? string.Empty : RenderProperty(lead, content.GetCell(row, lead)),
						["properties"] = RenderProperties(content, row, lead)
					}
				)))
			}
		);

	/// <summary>Renders rows as the cards of a grid.</summary>
	/// <param name="content">What the view shows.</param>
	/// <param name="rows">The rows to render.</param>
	protected virtual string RenderGallery(DatabaseViewContent content, IEnumerable<DatabaseRow> rows)
		=> RenderTemplate(
			"database_gallery",
			new RenderTokens {
				["size"] = (content.View.Card?.Size ?? DatabaseCardSize.Medium).ToString().ToLowerInvariant(),
				["contents"] = RenderCards(content, rows)
			}
		);

	/// <summary>
	/// Renders rows as cards: the cover that the view asks for, then the icon and title of the row, linked to its page, then its
	/// properties. A row without the image that the view asks for has a card without a cover.
	/// </summary>
	/// <param name="content">What the view shows.</param>
	/// <param name="rows">The rows to render.</param>
	protected virtual string RenderCards(DatabaseViewContent content, IEnumerable<DatabaseRow> rows) {
		// The cover comes from the row's page, or from the first image of a column of files.
		var card = content.View.Card ?? new DatabaseCard();
		var coverColumn = card.Cover == DatabaseCardCover.Column ? content.FindColumn(card.CoverColumn) : null;
		return Merge(rows.Select(row => {
			var cover = card.Cover switch {
				DatabaseCardCover.PageCover => Encode(row.CoverUrl, true, false, false),
				DatabaseCardCover.PageContent => Encode(row.ContentImageUrl, true, false, false),
				DatabaseCardCover.Column when coverColumn != null &&
					FindValue<FilesValue>(content.GetCell(row, coverColumn))?.Files.FirstOrDefault(file => file.Type == MediaType.Image) is { } image
					=> GetFileUrl(image, out _),
				_ => string.Empty
			};
			return RenderTemplate(
				"database_card",
				new RenderTokens(GetRowTokens(row)) {
					["url"] = Encode(row.Url, true, false, false),
					["icon"] = Render(row.Icon),
					["title"] = RenderRowTitle(row),
					["cover"] = cover.Length == 0
						? string.Empty
						: RenderTemplate(
							"database_card_cover",
							new RenderTokens {
								["url"] = cover,
								["fit"] = card.FitCover ? "contain" : "cover",
								// Only the cover of the page has a position of its own. An image without one is placed by the theme.
								["image_attributes"] = card.Cover == DatabaseCardCover.PageCover && row.CoverPosition is { } position
									? string.Create(CultureInfo.InvariantCulture, $" style=\"object-position:50% {position.ClipTo(0, 1) * 100:0.##}%\"")
									: string.Empty
							}
						),
					["properties"] = RenderProperties(content, row, null),
					["size"] = card.Size.ToString().ToLowerInvariant(),
					["density"] = card.Compact ? "compact" : "comfortable"
				}
			);
		}));
	}

	/// <summary>
	/// Returns the tokens of a row inside a view. The row keeps the type and source of its metadata, and each occurrence of it has an
	/// identifier of its own under the view, because several views, and several groups of one view, show the same row.
	/// </summary>
	/// <param name="row">The row.</param>
	protected virtual IEnumerable<KeyValuePair<string, object>> GetRowTokens(DatabaseRow row)
		=> new RenderTokens(row.Metadata) { ["object_id"] = Encode($"{_viewAnchor}-row-{++_viewRowCount}", true, false, false) };

	/// <summary>Renders the title of a row, as a link to the row's page when it has one.</summary>
	/// <param name="row">The row.</param>
	protected virtual string RenderRowTitle(DatabaseRow row) {
		var title = Render(row.Title.IsNullOrWhiteSpace() ? "Untitled" : row.Title);
		return ToLinkUrl(row.Url) is { } url ? RenderLink(url, title, string.Empty, string.Empty) : title;
	}

	/// <summary>
	/// Renders the properties of a row for a card or a list line: the values it has in the columns of the view. The column that holds
	/// the title is left out, because the title is already there, and so is a value that is empty.
	/// </summary>
	/// <param name="content">What the view shows.</param>
	/// <param name="row">The row.</param>
	/// <param name="lead">A column that is shown elsewhere on the line, or null.</param>
	protected virtual string RenderProperties(DatabaseViewContent content, DatabaseRow row, DatabaseViewContent.Column lead)
		=> Merge(content.Columns
			.Where(column => column.Index != lead?.Index && !column.Definition.IsTitle)
			.Select(column => RenderProperty(column, content.GetCell(row, column))));

	/// <summary>Renders one property of a row for a card or a list line, or nothing for an empty value.</summary>
	/// <param name="column">The column of the property.</param>
	/// <param name="value">The value the row has in the column.</param>
	protected virtual string RenderProperty(DatabaseViewContent.Column column, VisualValue value)
		=> IsEmpty(value)
			? string.Empty
			: RenderTemplate(
				"database_property",
				new RenderTokens {
					["name"] = Encode(column.Definition.Label, true, false, false),
					["property_type"] = Encode(column.Definition.Type, true, false, false),
					["contents"] = Render(value)
				}
			);

	/// <summary>Returns when the bar of a row on a timeline starts and ends, or null for a row without a start date.</summary>
	/// <param name="content">What the view shows.</param>
	/// <param name="row">The row.</param>
	/// <param name="start">The column of the start date, or null when the view names none.</param>
	/// <param name="end">The column of the end date, or null when the start date holds the whole range.</param>
	private (DateTimeOffset Start, DateTimeOffset End)? FindTimelineBar(
		DatabaseViewContent content,
		DatabaseRow row,
		DatabaseViewContent.Column start,
		DatabaseViewContent.Column end
	) {
		var date = start == null ? null : FindValue<DateValue>(content.GetCell(row, start))?.Date;
		if (date?.Start == null)
			return null;

		// A bar is at least its start day long, also when its dates are the wrong way round.
		var finish = (end == null ? null : FindValue<DateValue>(content.GetCell(row, end))?.Date?.Start) ?? date.End ?? date.Start.Value;
		return (date.Start.Value, finish < date.Start.Value ? date.Start.Value : finish);
	}

	/// <summary>Formats a date for the scripts of a page, with or without its time of day.</summary>
	/// <param name="date">The date.</param>
	/// <param name="includeTime">Whether the time of day and the offset from UTC are part of the date.</param>
	private static string FormatScriptDate(DateTimeOffset date, bool includeTime)
		=> date.ToString(includeTime ? "yyyy-MM-dd'T'HH:mm:sszzz" : "yyyy-MM-dd", CultureInfo.InvariantCulture);

	/// <summary>Creates a cell of plain text for a table that is built from figures.</summary>
	/// <param name="text">The text, or null for an empty cell.</param>
	private static TableCellBlock CreateTableCell(string text)
		=> new() { Text = [new TextInline { Text = text ?? string.Empty }] };

	#endregion

	#region Text

	protected override string Render(IEnumerable<VisualInline> text)
		=> Merge(text.Select(Render));

	protected override string Render(EquationInline text)
		=> RenderTemplate(
						"equation_inline",
						new RenderTokens {
							["expression"] = Encode(text.Expression, true, true, false),
						}
					);

	// Mentions degrade to plain text rather than throwing. Notion introduces mention
	// types without notice (link_mention is undocumented but live), and this renderer also
	// runs during the download phase for keyword extraction -- so a throw here aborts an
	// entire scheduled mirror rather than spoiling one span of text.

	protected override string Render(TextInline text) {
		var isUrl = text.Url is not null;
		var urlInfo = isUrl ? (Url: text.Url, Icon: string.Empty, Indicator: string.Empty) : default;
		return RenderText(text.Text, isUrl, text.Style.Bold, text.Style.Italic, text.Style.StrikeThrough, text.Style.Underline, text.Style.Code, text.Style.Color, urlInfo);
	}

	protected override string Render(ReferenceInline text) => RenderReference(text.Reference, true);

	protected override string Render(PersonInline text) => Render(text.Person);

	protected override string Render(DateInline text) => Render(text.Date);

	protected override string Render(BadgeInline text) => RenderBadge(text.Text, text.Color);

	protected override string RenderBadge(string text, Color color)
		=> RenderTemplate(
					"text_badge",
					new RenderTokens {
						["color"] = ToColorString(color),
						["text"] = Render(text)
					}
				);

	/// <summary>
	/// Renders text as a link to an address. An empty address names the current document and stays a link. An address that a browser
	/// would run instead of following, such as one of the <c>javascript</c> scheme, is no link, and its text is returned without one.
	/// </summary>
	/// <param name="url">The address the link leads to.</param>
	/// <param name="text">The rendered text of the link.</param>
	/// <param name="icon">The rendered icon shown before the text, or empty for none.</param>
	/// <param name="indicator">The rendered indicator shown before the text, or empty for none.</param>
	protected virtual string RenderLink(string url, string text, string icon, string indicator) {
		// Text, references and link values all come here with an address their author wrote, so the check is made once for all of them.
		if (!url.IsNullOrWhiteSpace() && !Tools.Url.IsNavigable(url))
			return text;

		return RenderTemplate(
			RenderingContext.RenderingStack.Any(node => node is HeadingBlock) ? "header_link" : "text_link",
			new RenderTokens {
				["url"] = Encode(url, true, false, false),
				["text"] = text,
				["icon"] = icon,
				["indicator"] = indicator
			}
		);
	}

	#endregion

	#region Page

	protected override string Render(DocumentBlock page) {
		var previousTheme = _theme;
		var previousTokens = _tokens;
		if (page.Themes.Length > 0)
			_theme = LoadThemes(page.Themes);
		_tokens = new Dictionary<string, object>(_tokens, StringComparer.Ordinal);
		foreach (var token in page.Tokens)
			_tokens[token.Key] = token.Value;
		try {
			foreach (var slot in page.Slots)
				_tokens[slot.Key] = Render(slot.Value);
			var contents = page.ShowPageHeader ? RenderPageContent(page) : RenderChildPageItems();
			return page.RenderFrame ? RenderPageInternal(page, contents) : contents;
		} finally {
			_theme = previousTheme;
			_tokens = previousTokens;
		}
	}

	protected virtual string RenderPageInternal(DocumentBlock page, string contents) {
		var framingTokens = new RenderTokens(page) {
			["object-id"] = Encode(page.Metadata.SourceId ?? RenderingContext.GetAnchor(page), true, false, false),
			["object-type"] = Render(page.Metadata.ObjectType),
			["created_time"] = page.CreatedTime,
			["last_updated_time"] = page.UpdatedTime,
			["type"] = "page",
			["id"] = Encode(page.Metadata.SourceId ?? RenderingContext.GetAnchor(page), true, false, false),
			["style"] = Render(page.PageStyle),
			["title"] = Render(page.Title),
			["description"] = Render(page.Description),
			["keywords"] = Render(string.Join(", ", page.Keywords)),
			["author"] = Render(page.Author)
		};
		return RenderTemplate(
			"page",
			new RenderTokens(framingTokens) {
				["page_content"] = contents
			}
		);
	}

	protected virtual string RenderPageContent(DocumentBlock page) {
		var hasCover = !string.IsNullOrEmpty(page.CoverUrl);
		var useCoverTitle = page.TitleOnCover;
		var title = Render(page.Title);
		var subtitle = page.Subtitle.Length > 0 ? Render(page.Subtitle) : string.Empty;
		var subtitleOnCover = hasCover && useCoverTitle && subtitle.Length > 0 &&
			_theme.Tokens.TryGetValue("page_subtitle_placement", out var subtitlePlacement) &&
			string.Equals(Convert.ToString(subtitlePlacement, CultureInfo.InvariantCulture), "cover", StringComparison.Ordinal);
		var cover = hasCover ? RenderTemplate(
			"page_cover",
			new RenderTokens {
				["cover_url"] = Encode(CssUrl(page.CoverUrl), true, false, false),
				// The declaration follows the image in the cover's style, and a cover without a position leaves that style as it was.
				["cover_position"] = page.CoverPosition is { } position
					? string.Create(CultureInfo.InvariantCulture, $";background-position:50% {position.ClipTo(0, 1) * 100:0.##}%")
					: string.Empty,
				["cover_title"] = useCoverTitle ? RenderTemplate("page_cover_title", new() {
					["text"] = title,
					["cover_subtitle"] = subtitleOnCover ? RenderTemplate("page_cover_subtitle", new() { ["subtitle"] = subtitle, ["description"] = subtitle }) : string.Empty
				}) : string.Empty
			}
		) : string.Empty;
		return RenderTemplate(
			"page_content",
			new RenderTokens(page) {
				["id"] = Encode(RenderingContext.GetAnchor(page), true, false, false),
				["title"] = title,
				["page_name"] = Render(page.Name),
				["page_title"] = RenderTemplate("page_title", new() { ["text"] = !useCoverTitle ? title : string.Empty }),
				["page_subtitle"] = subtitle.Length > 0 && !subtitleOnCover ? RenderTemplate("page_subtitle", new() { ["subtitle"] = subtitle, ["description"] = subtitle }) : string.Empty,
				["page_cover"] = cover,
				["page_format"] = RenderPageFormat(page),
				["thumbnail"] = page.Icon switch {
					{ Emoji.Length: > 0 } => RenderTemplate(
						!string.IsNullOrEmpty(page.CoverUrl) ? "thumbnail_emoji_on_cover" : "thumbnail_emoji",
						new RenderTokens { ["thumbnail_emoji"] = Render(page.Icon.Emoji) }
					),
					{ Url.Length: > 0 } => RenderTemplate(
						!string.IsNullOrEmpty(page.CoverUrl) ? "thumbnail_image_on_cover" : "thumbnail_image",
						new RenderTokens { ["thumbnail_url"] = Encode(page.Icon.Url, true, false, false) }
					),
					_ => string.Empty
				},
				["children"] = RenderChildPageItems(),
				["created_time"] = page.CreatedTime,
				["last_updated_time"] = page.UpdatedTime
			}
		);
	}

	/// <summary>
	/// Returns the classes that say how the author formatted the whole page: as wide as the window or as a document, in small text and in a
	/// font of its own.
	/// Each class follows a space, so that a template writes the token straight after its own classes and a page without a format renders
	/// as it did before. The themes in use keep one width when their <c>page_full_width</c> token is <c>off</c>.
	/// </summary>
	/// <param name="page">The page.</param>
	protected virtual string RenderPageFormat(DocumentBlock page) {
		var classes = new List<string>();
		var keepsOneWidth = _theme.Tokens.TryGetValue("page_full_width", out var fullWidth) &&
			string.Equals(Convert.ToString(fullWidth, CultureInfo.InvariantCulture), "off", StringComparison.Ordinal);
		if (page.FullWidth is { } isFullWidth && !keepsOneWidth)
			classes.Add(isFullWidth ? "ln-page-full-width" : "ln-page-normal-width");
		if (page.SmallText)
			classes.Add("ln-page-small-text");
		if (page.Font == PageFont.Serif)
			classes.Add("ln-page-font-serif");
		else if (page.Font == PageFont.Mono)
			classes.Add("ln-page-font-mono");
		return string.Concat(classes.Select(name => " " + name));
	}

	protected override string Render(TemplateBlock template) {
		var previousTheme = _theme;
		var previousTokens = _tokens;
		if (template.Themes.Length > 0)
			_theme = LoadThemes(template.Themes);
		_tokens = new Dictionary<string, object>(_tokens, StringComparer.Ordinal);
		foreach (var token in template.Tokens)
			_tokens[token.Key] = token.Value;
		try {
			var tokens = new RenderTokens(template);
			foreach (var slot in template.Slots)
				tokens[slot.Key] = Render(slot.Value);
			return RenderTemplate(template.Template, tokens);
		} finally {
			_theme = previousTheme;
			_tokens = previousTokens;
		}
	}

	protected override string Render(GroupBlock group) => RenderChildPageItems();

	protected override string Render(TableBlock block) {
		var table = RenderTemplate(
					"table",
					new RenderTokens(block) {
						["color"] = GetContainerColor(),
						["column_count"] = block.ColumnCount,
						["table_rows"] = RenderChildPageItems(),
					}
				);

		// A table with authored column widths is as wide as its columns and scrolls inside its container. Any other table is left to the theme.
		return block.ColumnWidths.Any(width => width > 0) ? RenderTemplate("table_scroll", new RenderTokens { ["contents"] = table }) : table;
	}

	protected override string Render(TableRowBlock block) {
		TableBlock table = RenderingContext.GetParentRenderingNode() as TableBlock;
		var rowIndex = RenderingContext.CurrentIndex;
		var hasRowHeader = table?.FirstRowIsHeader == true;
		var hasColHeader = table?.FirstColumnIsHeader == true;
		// The cells of the first row carry the authored widths of their columns, which the browser applies to the whole column.
		var widths = rowIndex == 0 && table != null ? table.ColumnWidths : [];
		return RenderTemplate(
			hasRowHeader && rowIndex == 0 ? "table_header_row" : "table_row",
			new RenderTokens(block) {
				["row_index"] = rowIndex,
				["table_row_cells"] = Merge(block.Cells.Select((cell, columnIndex) => RenderTemplate(
					hasRowHeader && rowIndex == 0 || hasColHeader && columnIndex == 0 ? "table_header_cell" : "table_cell",
					new RenderTokens(cell) {
						["row_id"] = Encode(RenderingContext.GetAnchor(block), true, false, false),
						["row_index"] = rowIndex,
						["col_index"] = columnIndex,
						["cell_attributes"] = columnIndex < widths.Length && widths[columnIndex] > 0
							? string.Create(CultureInfo.InvariantCulture, $" style=\"width:{widths[columnIndex]}px;min-width:{widths[columnIndex]}px\"")
							: string.Empty,
						["contents"] = Render(cell.Text)
					}
				)))
			}
		);
	}

	protected override string Render(TableCellBlock cell) => Render(cell.Text);

	protected override string Render(BreadcrumbBlock block) {
		return RenderTemplate(
			"breadcrumb",
			new RenderTokens(block) {
				["breadcrumb_items"] = Merge(block.Items.Select(item => RenderTemplate(
					!item.Reference.IsAvailable || string.IsNullOrWhiteSpace(item.Reference.Url) || item.IsCurrent ? "breadcrumb_item_disabled" : "breadcrumb_item",
					new RenderTokens {
						["type"] = "reference",
						["data"] = Render(item.Reference.Icon?.Emoji ?? item.Reference.Icon?.Url),
						["text"] = Render(item.Reference.Label),
						["url"] = Encode(item.Reference.Url, true, false, false),
						["icon"] = Render(item.Reference.Icon)
					}
				)))
			}
		);
	}

	protected override string RenderBulletedList(ListBlock bullets)
		=> RenderTemplate(
					"bulleted_list",
					new RenderTokens(bullets) {
						["contents"] = Merge(bullets.Items.Select((bullet, index) => Render((VisualNode)bullet, bullets.Start + index))),
						["start"] = bullets.Start,
						["color"] = GetContainerColor(bullets.Color)
					}
				);

	protected override string RenderBulletedItem(int number, ListItemBlock block) {

		return RenderTemplate(
			"bulleted_list_item",
			new RenderTokens(block) {
				["number"] = number,
				["contents"] = Render(block.Text),
				["color"] = ToColorString(block.Color),
				["children"] = RenderChildPageItems(),
			}
		);
	}

	protected override string Render(CalloutBlock block)
		=> RenderTemplate(
					"callout",
					new RenderTokens(block) {
						["icon"] = Render(block.Icon),
						["text"] = Render(block.Text),
						["color"] = ToColorString(block.Color),
						["children"] = RenderChildPageItems()
					}
				);

	protected override string Render(ReferenceBlock block) {
		// Visibility belongs to the nearest document, independently of presentation themes.
		if (block.IsEmbeddedPage && RenderingContext.RenderingStack.OfType<DocumentBlock>().LastOrDefault()?.HideEmbeddedPages == true)
			return string.Empty;
		var contents = RenderReference(block.Reference, false);
		return block.IsEmbeddedPage
			? RenderTemplate("embedded_page", new RenderTokens(block) { ["contents"] = contents })
			: contents;
	}

	protected override string Render(RawHtmlBlock block) => block.Html;

	protected override string Render(CodeBlock block) {
		if (block.Language == CodeLanguage.Mermaid)
			return RenderMermaid(block);

		var rawCode = block.Code;
		var lang = typeof(CodeLanguage).GetField(block.Language.ToString())?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? "text";

		return RenderTemplate(
			"code",
			new RenderTokens(block) {
				["language"] = lang,
				["language_name"] = Encode(block.Language switch {
					CodeLanguage.Text => "Plain text",
					CodeLanguage.CSharp => "C#",
					CodeLanguage.CPlusPlus => "C++",
					CodeLanguage.FSharp => "F#",
					CodeLanguage.ObjectiveC => "Objective-C",
					CodeLanguage.VbNet => "VB.NET",
					CodeLanguage.VisualBasic => "Visual Basic",
					CodeLanguage.Javascript => "JavaScript",
					CodeLanguage.Typescript => "TypeScript",
					CodeLanguage.LiveScript => "LiveScript",
					CodeLanguage.Powershell => "PowerShell",
					CodeLanguage.Coffeescript => "CoffeeScript",
					CodeLanguage.Webassembly => "WebAssembly",
					CodeLanguage.Graphql => "GraphQL",
					CodeLanguage.LlvmIr => "LLVM IR",
					CodeLanguage.Ardunio => "Arduino",
					CodeLanguage.Elixer => "Elixir",
					CodeLanguage.Html or CodeLanguage.Css or CodeLanguage.Json or CodeLanguage.Xml or CodeLanguage.Yaml
						or CodeLanguage.Sql or CodeLanguage.Scss or CodeLanguage.Toml or CodeLanguage.Llvm
						or CodeLanguage.Abap or CodeLanguage.Bnf or CodeLanguage.Ebnf or CodeLanguage.Glsl
						or CodeLanguage.Php or CodeLanguage.Vhdl => block.Language.ToString().ToUpperInvariant(),
					_ => Enum.IsDefined(block.Language) ? block.Language.ToString() : "Plain text"
				}, true, false, false),
				["code"] = Encode(rawCode, true, true, false),
				["raw_code"] = rawCode
			}
		);
	}

	protected virtual string RenderMermaid(CodeBlock block) {
		return RenderTemplate(
			"mermaid",
			new RenderTokens(block) {
				["code"] = Encode(block.Code, true, false, false),
				["caption"] = Render(block.Caption),
				["runtime"] = _mermaidRuntimeMarker
			}
		);
	}

	protected override string Render(ColumnBlock block)
		=> RenderChildPageItems();

	protected override string Render(ColumnListBlock block)
		=> block.Columns.Length switch {
			0 => RenderTemplate(
					"column_list_1",
					new RenderTokens(block) {
						["column_1"] = string.Empty,
					}
				),
			var item and > 0 and <= 12 => RenderTemplate(
					$"column_list_{item}",
					new RenderTokens(
						RenderTokens
							.ExtractTokens(block)
							.Concat(
								Enumerable.Range(0, item).Select(
										index => new KeyValuePair<string, object>($"column_{index + 1}", (object)Render((VisualNode)block.Columns[index]))
								)
							)
							.Append(new KeyValuePair<string, object>("row_attributes", GetColumnRowAttributes(block)))
					)
				),
			var item => throw new InvalidOperationException($"Unable to render pages with {item} or more columns")
		};

	/// <summary>
	/// Gets the attributes that give the columns of a row their authored shares of it. The row itself carries them, because a wrapper
	/// around the row would come between it and the element that the styles of a website find it through.
	/// </summary>
	/// <param name="block">The columns.</param>
	/// <returns>The attributes with a leading space, or nothing when no column has an authored width, so that the theme lays them out.</returns>
	private static string GetColumnRowAttributes(ColumnListBlock block) {
		var weights = block.Columns.Where(column => column.Width > 0).Select(column => column.Width.Value).ToArray();
		if (weights.Length == 0)
			return string.Empty;

		// A column without a width takes the average of the others.
		var average = weights.Average();
		var shares = block.Columns
			.Select((column, index) => (Number: index + 1, Weight: column.Width > 0 ? column.Width.Value : average))
			.Select(column => string.Create(CultureInfo.InvariantCulture, $"--ln-column-{column.Number}:{column.Weight:0.####}"))
			.ToDelimittedString(";");
		return $" data-ln-column-weights style=\"{shares}\"";
	}

	protected override string Render(DividerBlock block)
		=> RenderTemplate("divider");

	protected override string Render(EquationBlock block)
		=> RenderTemplate(
						"equation_block",
						new RenderTokens(block) {
							["expression"] = Encode(block.Expression, true, true, false),
						}
					);

	protected override string Render(HeadingBlock block)
		=> block.Level switch {
			1 => RenderHeadingOne(block),
			2 => RenderHeadingTwo(block),
			3 => RenderHeadingThree(block),
			4 => RenderHeadingFour(block),
			_ => throw new ArgumentOutOfRangeException(nameof(block.Level))
		};

	protected virtual string RenderHeadingOne(HeadingBlock block)
		=> block.IsToggleable switch {

			true => RenderTemplate(
				block.IsOpen ? "toggle_open" : "toggle_closed",
				new RenderTokens(block) {
					["toggle_id"] = $"toggle_{++_toggleCount}",
					["title"] = RenderTemplate(
						"heading_1",
						new RenderTokens(block) {
							["text"] = Render(block.Text),
							["color"] = ToColorString(block.Color)
						}
					),
					["color"] = ToColorString(block.Color),
					["children"] = RenderChildPageItems(),
				}
			),

			false => RenderTemplate(
					"heading_1",
					new RenderTokens(block) {
						["text"] = Render(block.Text),
						["color"] = ToColorString(block.Color)
					}
				)
		};

	protected virtual string RenderHeadingTwo(HeadingBlock block)
		=> block.IsToggleable switch {
			true => RenderTemplate(
				block.IsOpen ? "toggle_open" : "toggle_closed",
				new RenderTokens(block) {
					["toggle_id"] = $"toggle_{++_toggleCount}",
					["title"] = RenderTemplate(
						"heading_2",
						new RenderTokens(block) {
							["text"] = Render(block.Text),
							["color"] = ToColorString(block.Color)
						}
					),
					["color"] = ToColorString(block.Color),
					["children"] = RenderChildPageItems(),
				}
			),
			false => RenderTemplate(
				"heading_2",
				new RenderTokens(block) {
					["text"] = Render(block.Text),
					["color"] = ToColorString(block.Color)
				}
			)
		};

	protected virtual string RenderHeadingThree(HeadingBlock block)
		=> block.IsToggleable switch {
			true => RenderTemplate(
				block.IsOpen ? "toggle_open" : "toggle_closed",
				new RenderTokens(block) {
					["toggle_id"] = $"toggle_{++_toggleCount}",
					["title"] = RenderTemplate(
						"heading_3",
						new RenderTokens(block) {
							["text"] = Render(block.Text),
							["color"] = ToColorString(block.Color)
						}
					),
					["color"] = ToColorString(block.Color),
					["children"] = RenderChildPageItems(),
				}
			),
			false => RenderTemplate(
				"heading_3",
				new RenderTokens(block) {
					["text"] = Render(block.Text),
					["color"] = ToColorString(block.Color)
				}
			)
		};

	/// <summary>Renders a heading of the fourth level, inside a toggle when it can be folded.</summary>
	/// <param name="block">The heading.</param>
	protected virtual string RenderHeadingFour(HeadingBlock block)
		=> block.IsToggleable switch {
			true => RenderTemplate(
				block.IsOpen ? "toggle_open" : "toggle_closed",
				new RenderTokens(block) {
					["toggle_id"] = $"toggle_{++_toggleCount}",
					["title"] = RenderTemplate(
						"heading_4",
						new RenderTokens(block) {
							["text"] = Render(block.Text),
							["color"] = ToColorString(block.Color)
						}
					),
					["color"] = ToColorString(block.Color),
					["children"] = RenderChildPageItems(),
				}
			),
			false => RenderTemplate(
				"heading_4",
				new RenderTokens(block) {
					["text"] = Render(block.Text),
					["color"] = ToColorString(block.Color)
				}
			)
		};

	protected override string RenderNumberedItem(int number, ListItemBlock block)
		=> RenderTemplate(
					"numbered_list_item",
					new RenderTokens(block) {
						["number"] = number,
						["contents"] = Render(block.Text),
						["color"] = ToColorString(block.Color),
						["children"] = RenderChildPageItems(),
					}
				);

	protected override string RenderNumberedList(ListBlock items)
		=> RenderTemplate(
					"numbered_list",
					new RenderTokens(items) {
						["contents"] = Merge(items.Items.Select((item, index) => Render((VisualNode)item, items.Start + index))),
						["start"] = items.Start,
						["color"] = GetContainerColor(items.Color)
					}
				);

	protected override string Render(ParagraphBlock block) {

		return RenderTemplate(
				"paragraph",
				new RenderTokens(block) {
					["contents"] = Render(block.Text),
					["color"] = ToColorString(block.Color),
					["children"] = RenderChildPageItems(),
				}
			);
	}

	protected override string Render(QuoteBlock block)
		=> RenderTemplate(
					"quote",
					new RenderTokens(block) {
						["text"] = Render(block.Text),
						["color"] = ToColorString(block.Color),
						["children"] = RenderChildPageItems(),
					}
				);

	protected override string Render(TableOfContentsBlock block)
		=> RenderTemplate(
					"table_of_contents",
					new RenderTokens(block) {
						["color"] = ToColorString(block.Color)
					}
				);

	protected override string Render(ToDoBlock block)
		=> RenderTemplate(
					"to_do",
					new RenderTokens(block) {
						["text"] = Render(block.Text),
						["checked"] = block.IsChecked ? "checked" : string.Empty,
						["color"] = ToColorString(block.Color),
						["children"] = RenderChildPageItems(),
					}
				);

	protected override string Render(TabsBlock block)
		=> RenderTemplate("tabs", new RenderTokens(block) {
			["children"] = RenderChildPageItems()
		});

	protected override string Render(TabBlock block)
		=> RenderTemplate("tab", new RenderTokens(block) {
			["title"] = Render(block.Text),
			["icon"] = Render(block.Icon),
			["color"] = ToColorString(block.Color),
			["children"] = RenderChildPageItems()
		});

	protected override string Render(ToggleBlock block)
		=> RenderTemplate(
					block.IsOpen ? "toggle_open" : "toggle_closed",
					new RenderTokens(block) {
						["toggle_id"] = $"toggle_{++_toggleCount}",
						["title"] = Render(block.Text),
						["color"] = ToColorString(block.Color),
						["children"] = RenderChildPageItems(),
					}
				);

	protected override string RenderText(string content, bool isUrl, bool isBold, bool isItalic, bool isStrikeThrough, bool isUnderline, bool isCode, Color color, (string Url, string Icon, string Indicator) urlInfo = default) {
		if (isUrl)

			return RenderLink(
				urlInfo.Url ?? string.Empty,
				RenderText(content, false, isBold, isItalic, isStrikeThrough, isUnderline, isCode, color),
				urlInfo.Icon ?? string.Empty,
				urlInfo.Indicator ?? string.Empty
			);

		if (isBold)
			return RenderTemplate(
				"text_bold",
				new RenderTokens {
					["text"] = RenderText(content, false, false, isItalic, isStrikeThrough, isUnderline, isCode, color)
				}
			);

		if (isItalic)
			return RenderTemplate(
				"text_italic",
				new RenderTokens {
					["text"] = RenderText(content, false, false, false, isStrikeThrough, isUnderline, isCode, color)
				}
			);

		if (isStrikeThrough)
			return RenderTemplate(
				"text_strikethrough",
				new RenderTokens {
					["text"] = RenderText(content, false, false, false, false, isUnderline, isCode, color)
				}
			);

		if (isUnderline)
			return RenderTemplate(
				"text_underline",
				new RenderTokens {
					["text"] = RenderText(content, false, false, false, false, false, isCode, color)
				}
			);

		if (isCode)
			return RenderTemplate(
				"text_code",
				new RenderTokens {
					["text"] = Render(content),
				}
			);

		if (color != Color.Default)
			return RenderTemplate(
				"text_colored",
				new RenderTokens {
					["color"] = ToColorString(color),
					["text"] = RenderText(content, false, false, false, false, false, false, Color.Default)
				}
			);

		return RenderTemplate(
			"text",
			new RenderTokens {
				["text"] = Render(content),
			}
		);
	}

	protected virtual string RenderReference(Reference reference, bool isInline) {
		var text = !reference.IsAvailable || reference.Url == null
			? Render(reference.Label)
			: RenderText(
				reference.Label, true, false, false, false, false, false, Color.Default,
				(reference.Url, Render(reference.Icon), reference.ShowIndicator && reference.Icon != null ? RenderTemplate("indicator_link") : string.Empty)
			);
		return isInline ? text : RenderTemplate(
			"paragraph",
			new RenderTokens {
				["contents"] = text,
				["color"] = Color.Default,
				["children"] = string.Empty
			}
		);
	}

	protected override string Render(Icon icon)
		=> icon switch {
					{ Emoji.Length: > 0 } => RenderTemplate("icon_emoji", new RenderTokens { ["emoji"] = Render(icon.Emoji) }),
					{ Url.Length: > 0 } => RenderTemplate("icon_image", new RenderTokens {
						["url"] = Encode(icon.Url, true, false, false),
						["alt"] = Encode(icon.AltText, true, false, false)
					}),
			_ => string.Empty
		};

	protected override string Render(BookmarkBlock block) {
		string WebUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
			(uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
				? Encode(value, true, false, false) : string.Empty;
		// The preview image and the site icon are on the web, or files that the host stored and addresses by a path. Nothing else is shown,
		// because both addresses come from the bookmarked page.
		string ImageUrl(string value) => WebUrl(value) is { Length: > 0 } web ? web
			: !string.IsNullOrWhiteSpace(value) && !value.StartsWith('/') && !value.Contains(':') && Uri.TryCreate(value, UriKind.Relative, out _)
				? Encode(value, true, false, false) : string.Empty;
		var image = ImageUrl(block.ImageUrl);
		var icon = ImageUrl(block.IconUrl);
		return RenderTemplate("bookmark", new RenderTokens(block) {
			["url"] = WebUrl(block.Url),
			["title"] = Encode(string.IsNullOrWhiteSpace(block.Title) ? block.Url : block.Title, true, false, false),
			["description"] = Encode(block.Description, true, false, false),
			["display_url"] = Encode(block.Url, true, false, false),
			["image"] = string.IsNullOrEmpty(image) ? string.Empty : RenderTemplate("bookmark_image", new RenderTokens { ["url"] = image }),
			["icon"] = string.IsNullOrEmpty(icon) ? string.Empty : RenderTemplate("bookmark_icon", new RenderTokens { ["url"] = icon }),
			["caption"] = Render(block.Caption)
		});
	}

	protected override string Render(MediaBlock block)
		=> block.Type switch {
			MediaType.Audio => RenderAudio(block),
			MediaType.Image => RenderImage(block),
			MediaType.Pdf => RenderPdf(block),
			MediaType.File => RenderFile(block),
			MediaType.Video => RenderVideo(block),
			MediaType.Embed => RenderEmbed(block),
			_ => RenderUnsupported(block)
		};

	protected virtual string RenderAudio(MediaBlock block)
		=> RenderTemplate(
					"audio",
					new RenderTokens(block) {
						["caption"] = Render(block.Caption),
						["url"] = GetFileUrl(block, out _)
					}
				);

	protected virtual string RenderImage(MediaBlock block)
		=> RenderTemplate(
						"image",
						new RenderTokens(block) {
							["url"] = GetFileUrl(block, out _),
							["caption"] = Render(block.Caption),
							// Plain text for attributes: the caption is rendered markup.
							["alt_text"] = Encode(block.AltText, true, false, false),
							["figure_attributes"] = GetFigureAttributes(block),
							["image_attributes"] = GetImageAttributes(block)
						}
					);

	protected virtual string RenderPdf(MediaBlock block)
		=> RenderTemplate(
					"pdf",
					new RenderTokens(block) {
						["caption"] = Render(block.Caption),
						["caption_text"] = GetCaptionText(block),
						["url"] = GetFileUrl(block, out _),
						["figure_attributes"] = GetFigureAttributes(block),
						["frame_attributes"] = GetFrameAttributes(block)
					}
				);

	protected virtual string RenderFile(MediaBlock block) {
		var url = GetFileUrl(block, out var filename);
		return RenderTemplate(
			"file",
			new RenderTokens(block) {
				["filename"] = Render(filename),
				["caption"] = Render(block.Caption),
				["url"] = url,
				["size"] = Render(block.Size),
			}
		);
	}

	protected virtual string RenderVideo(MediaBlock block) {
		if (block.Provider != EmbedProvider.None)
			return RenderSocialMediaVideo(block, block.Provider, block.ProviderId ?? string.Empty, Render(block.Caption));
		return RenderTemplate(
			"embed_video",
			new RenderTokens(block) {
				["caption"] = Render(block.Caption),
				["url"] = GetFileUrl(block, out _),
				["figure_attributes"] = GetFigureAttributes(block),
				["frame_attributes"] = GetFrameAttributes(block)
			}
		);
	}

	protected virtual string RenderEmbed(MediaBlock block) {
		if (string.IsNullOrWhiteSpace(block.Url) && string.IsNullOrWhiteSpace(block.ProviderId))
			return RenderUnsupported(block);
		if (block.Provider == EmbedProvider.Twitter)
			return RenderTemplate(
				"embed_x",
				new RenderTokens(block) {
					["url"] = GetFileUrl(block, out _),
					["caption"] = Render(block.Caption)
				}
			);
		if (block.Provider != EmbedProvider.None)
			return RenderSocialMediaVideo(block, block.Provider, block.ProviderId ?? string.Empty, Render(block.Caption));

		// Any other web address is shown in a frame of its own, or as a link on a page that loads nothing from the web. An address that a
		// browser cannot open has nothing to show.
		if (!Uri.TryCreate(block.Url, UriKind.Absolute, out var address) || (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps))
			return RenderUnsupported(block);
		return RenderTemplate(
			"embed_generic",
			new RenderTokens(block) {
				["url"] = GetFileUrl(block, out _),
				["caption"] = Render(block.Caption),
				["caption_text"] = GetCaptionText(block),
				["figure_attributes"] = GetFigureAttributes(block),
				["frame_attributes"] = GetFrameAttributes(block)
			}
		);
	}

	protected virtual string RenderSocialMediaVideo(MediaBlock block, EmbedProvider platform, string videoID, string caption) {
		return platform switch {
			EmbedProvider.YouTube => RenderTemplate(
				"embed_youtube",
				new RenderTokens(block) {
					["caption"] = caption,
					["caption_text"] = GetCaptionText(block),
					["video_id"] = Encode(videoID, true, false, false),
					["figure_attributes"] = GetFigureAttributes(block),
					["frame_attributes"] = GetFrameAttributes(block)
				}),
			EmbedProvider.Rumble => RenderTemplate(
				"embed_rumble",
				new RenderTokens(block) {
					["caption"] = caption,
					["caption_text"] = GetCaptionText(block),
					["video_id"] = Encode(videoID, true, false, false),
					["figure_attributes"] = GetFigureAttributes(block),
					["frame_attributes"] = GetFrameAttributes(block)
				}),
			EmbedProvider.BitChute => RenderTemplate(
				"embed_bitchute",
				new RenderTokens(block) {
					["caption"] = caption,
					["caption_text"] = GetCaptionText(block),
					["video_id"] = Encode(videoID, true, false, false),
					["figure_attributes"] = GetFigureAttributes(block),
					["frame_attributes"] = GetFrameAttributes(block)
				}),
			EmbedProvider.Vimeo => RenderTemplate(
				"embed_vimeo",
				new RenderTokens(block) {
					["caption"] = caption,
					["caption_text"] = GetCaptionText(block),
					["video_id"] = Encode(videoID, true, false, false),
					["figure_attributes"] = GetFigureAttributes(block),
					["frame_attributes"] = GetFrameAttributes(block)
				}),
			_ => throw new NotSupportedException(platform.ToString())
		};
	}

	protected override string RenderUnsupported(VisualNode node) {
		var diagnostic = node is UnsupportedBlock unsupported ? unsupported.Diagnostic ?? unsupported.FallbackText : "Unsupported " + node.GetType().Name;
		var tokens = new RenderTokens(node) {
			["json"] = Encode(diagnostic, true, false, false),
			["text"] = node is UnsupportedBlock fallback ? Render(fallback.FallbackText) : string.Empty
		};

		// A block of an unknown kind says which kind it is, unless its metadata already does.
		if (node is UnsupportedBlock { Metadata.Type: null } unknown)
			tokens["type"] = Encode(unknown.Type, true, false, false);
		return RenderTemplate("unsupported", tokens);
	}

	#endregion

	#region Aux

	/// <summary>
	/// Returns the address of a row or a view as a link may follow it, or null when it has none or following it could run script in the
	/// page instead of navigating.
	/// </summary>
	/// <param name="url">The address.</param>
	protected static string ToLinkUrl(string url) => Tools.Url.IsNavigable(url) ? url : null;

	/// <summary>Returns a figure as JSON can write it, or null for a missing figure and for one that is not a finite number.</summary>
	/// <param name="value">The figure.</param>
	protected static double? ToFinite(double? value) => value is { } number && double.IsFinite(number) ? number : null;

	/// <summary>
	/// Shares the twelve columns of a dashboard row among its widgets. A widget keeps the width it was given, between one and twelve.
	/// The widgets without a width share what is left evenly, the first of them taking the columns an even share leaves over. When the
	/// sized widgets leave less than a column each, the others share a full row of their own, onto which the grid wraps them.
	/// </summary>
	/// <param name="widths">The width of each widget in twelfths, or null for a widget without one.</param>
	protected static int[] ShareDashboardRow(int?[] widths) {
		const int Columns = 12;
		var sized = widths.Where(width => width != null).Sum(width => width.Value.ClipTo(1, Columns));
		var unsized = widths.Count(width => width == null);
		if (unsized == 0)
			return widths.Select(width => width.Value.ClipTo(1, Columns)).ToArray();

		// More widgets than columns get a column each.
		var free = Columns - sized >= unsized ? Columns - sized : Columns;
		var share = Math.Max(1, free / unsized);
		var spare = free >= unsized ? free % unsized : 0;
		var spans = new int[widths.Length];
		for (var index = 0; index < widths.Length; index++)
			spans[index] = widths[index]?.ClipTo(1, Columns) ?? share + (spare-- > 0 ? 1 : 0);
		return spans;
	}

	protected virtual string GetFileUrl(MediaBlock file, out string filename) {
		filename = file.FileName;
		return Encode(file.Url, true, false, false);
	}

	/// <summary>
	/// Returns the attributes that give the figure of a media its authored alignment and span, and a framed media its authored width.
	/// A media without them gets none, and its figure stays as its template wrote it.
	/// </summary>
	/// <param name="media">The media.</param>
	protected virtual string GetFigureAttributes(MediaBlock media) {
		// An image keeps its width on the image itself, where it scales with the picture. A frame is as wide as its figure.
		var isImage = media.Type == MediaType.Image;
		var classes = new List<string>();
		if (media.Alignment != MediaAlignment.Default && !(isImage && HasThemeModifier("image_align")))
			classes.Add("ln-media-" + media.Alignment.ToString().ToLowerInvariant());
		if (media.Span != MediaSpan.Natural)
			classes.Add(media.Span == MediaSpan.FullWidth ? "ln-media-full-width" : "ln-media-page-width");
		var width = !isImage && media.Span == MediaSpan.Natural && media.Width > 0 ? media.Width : null;
		if (width != null)
			classes.Add("ln-media-sized");

		// The classes are those of the base stylesheet, and the width is the figure's own.
		if (classes.Count == 0)
			return string.Empty;
		return " class=\"ln-media " + classes.ToDelimittedString(" ") + "\"" +
			(width != null ? string.Create(CultureInfo.InvariantCulture, $" style=\"max-width:{width}px\"") : string.Empty);
	}

	/// <summary>
	/// Returns the attributes that give an image its authored size. A narrow screen scales the image down and keeps its proportions.
	/// A theme that sets the width or the height of its images overrules that dimension. An image without a size gets none.
	/// </summary>
	/// <param name="media">The image.</param>
	protected virtual string GetImageAttributes(MediaBlock media) {
		// A theme that sets the width or the height of its images decides that dimension.
		var width = media.Width > 0 && !HasThemeModifier("image_width") ? media.Width : null;
		var height = media.Height > 0 && !HasThemeModifier("image_height") ? media.Height : null;
		var ratio = media.AspectRatio > 0 ? media.AspectRatio : null;

		// One dimension and the proportions give the other, which keeps the image's place on the page before it loads.
		if (ratio != null && width != null && height == null)
			height = (int)Math.Round(width.Value * ratio.Value);
		else if (ratio != null && height != null && width == null && media.Span == MediaSpan.Natural)
			width = (int)Math.Round(height.Value / ratio.Value);

		// The width is an attribute, which a narrow screen scales down. With a height it also fixes the proportions of the image's box,
		// so the authored height holds at the authored width and shrinks with it, and the picture fills that box.
		var attributes = new StringBuilder();
		if (width != null)
			attributes.Append(CultureInfo.InvariantCulture, $" width=\"{width}\"");
		if (width != null && height != null)
			attributes.Append(CultureInfo.InvariantCulture, $" height=\"{height}\" style=\"aspect-ratio:{width} / {height};object-fit:cover\"");
		else if (height != null)
			// A height without a width is a style, because the theme's own style lets the height follow the width.
			attributes.Append(
				CultureInfo.InvariantCulture,
				$" style=\"height:{height}px;{(media.Span == MediaSpan.Natural ? "width:auto;object-fit:contain" : "object-fit:cover")}\""
			);
		else if (ratio != null && width == null)
			attributes.Append(CultureInfo.InvariantCulture, $" style=\"aspect-ratio:1 / {ratio:0.####};object-fit:cover\"");
		return attributes.ToString();
	}

	/// <summary>
	/// Returns the attribute that gives the frame of a video, a document or an embedded page its authored height or proportions in place
	/// of the theme's own. The frame stays as wide as its figure, so it still narrows with the screen.
	/// </summary>
	/// <param name="media">The framed media.</param>
	protected virtual string GetFrameAttributes(MediaBlock media) {
		// The frame's box takes its height from this property of the theme's ratio box, as a share of its width or as a fixed height.
		var height = media.Width > 0 && media.Height > 0 && media.Span == MediaSpan.Natural
			? string.Create(CultureInfo.InvariantCulture, $"{media.Height.Value * 100d / media.Width.Value:0.####}%")
			: media.Height > 0
				? string.Create(CultureInfo.InvariantCulture, $"{media.Height}px")
				: media.AspectRatio > 0
					? string.Create(CultureInfo.InvariantCulture, $"{media.AspectRatio.Value * 100:0.####}%")
					: null;
		return height == null ? string.Empty : " style=\"--bs-aspect-ratio:" + height + "\"";
	}

	/// <summary>Whether the themes in use supply a modifier, as an include with content. An authored size or alignment then gives way to it.</summary>
	/// <param name="include">The name of the modifier's include, without its extension.</param>
	protected bool HasThemeModifier(string include)
		=> _theme.Tokens.TryGetValue("include://" + include + ".inc", out var value) && !Convert.ToString(value, CultureInfo.InvariantCulture).IsNullOrWhiteSpace();

	/// <summary>Returns the caption as plain text for an attribute, because a rendered caption is markup. A media's own plain text comes first.</summary>
	/// <param name="media">The media.</param>
	protected virtual string GetCaptionText(MediaBlock media)
		=> Encode(
			!string.IsNullOrEmpty(media.AltText) ? media.AltText : new TextRenderer().RenderSnippet(new ParagraphBlock { Text = media.Caption }).Trim(),
			true,
			false,
			false
		);

	protected virtual string RenderTemplate(string widgetType)
		=> RenderTemplate(widgetType, new RenderTokens());

	protected virtual string RenderTemplate(string widget, RenderTokens tokens) {
		var previousTokens = _tokens;
		_tokens = new Dictionary<string, object>(_tokens, StringComparer.Ordinal);
		foreach (var token in tokens)
			_tokens[token.Key] = token.Value ?? string.Empty;
		if (tokens.Node != null)
			_tokens["object_id"] = Encode(RenderingContext.GetAnchor(tokens.Node), true, false, false);
		if (!_tokens.ContainsKey("color") && !_theme.Tokens.ContainsKey("color")) {
			var color = GetContainerColor();
			// A missing color must not activate background:inherit and reset legacy cover sizing/position.
			_tokens["color"] = color == ToColorString(Color.Default) ? string.Empty : color;
		}
		try {
			return _theme.Expand(FetchTemplate(widget, ".html"), _tokens);
		} finally {
			_tokens = previousTokens;
		}
	}

	protected virtual string FetchTemplate(string widgetName, string fileExt)
		=> _theme.GetTemplate(widgetName, fileExt);

	protected string GetContainerColor(Color color = Color.Default) {
		if (color != Color.Default)
			return ToColorString(color);
		if (_tokens.TryGetValue("color", out var ambientColor) || _theme.Tokens.TryGetValue("color", out ambientColor))
			return Convert.ToString(ambientColor, CultureInfo.InvariantCulture) ?? string.Empty;
		// Synthetic containers inherit the nearest source block's color, including its default.
		for (var index = RenderingContext.RenderingStack.Count - 2; index >= 0; index--)
			switch (RenderingContext.RenderingStack[index]) {
				case CalloutBlock block:
					return ToColorString(block.Color);
				case QuoteBlock block:
					return ToColorString(block.Color);
				case ParagraphBlock block:
					return ToColorString(block.Color);
				case HeadingBlock block:
					return ToColorString(block.Color);
				case ToDoBlock block:
					return ToColorString(block.Color);
				case TabBlock block:
					return ToColorString(block.Color);
				case ToggleBlock block:
					return ToColorString(block.Color);
				case ListItemBlock block:
					return ToColorString(block.Color);
			}
		return ToColorString(Color.Default);
	}

	protected string ToColorString(Color color) => VisualFormatting.Color(color);

	// Only markup characters are encoded. Rendered pages are UTF-8, and WebUtility.HtmlEncode's numeric references for Latin-1 letters
	// ("Caf&#233;") show literally wherever the text is encoded again, such as a caption reused in an attribute or a script.
	internal static string HtmlEncodeText(string text) {
		if (string.IsNullOrEmpty(text) || text.IndexOfAny(['&', '<', '>', '"', '\'']) < 0)
			return text ?? string.Empty;
		var builder = new StringBuilder(text.Length + 16);
		foreach (var character in text)
			builder.Append(character switch {
				'&' => "&amp;",
				'<' => "&lt;",
				'>' => "&gt;",
				'"' => "&quot;",
				'\'' => "&#39;",
				_ => character.ToString()
			});
		return builder.ToString();
	}

	protected string Encode(string text, bool htmlEncode, bool escapeBraces, bool convertNewlinesToBreaks) {
		text ??= string.Empty;
		if (htmlEncode)
			text = HtmlEncodeText(text);
		// ThemeSession inserts render tokens literally; braces need no escaping.
		if (convertNewlinesToBreaks)
			text = text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "<br />");
		return text;
	}

	/// <summary>
	/// Replaces the first marker of a runtime with the runtime's template from its internal theme, and removes the others, so that a page
	/// loads the runtime once. Slots can be rendered and discarded, so the runtime is loaded only for markers that survive final
	/// composition.
	/// </summary>
	private string ResolveRuntime(string html, string marker, string theme, string template) {
		var runtimeIndex = html.IndexOf(marker, StringComparison.Ordinal);
		if (runtimeIndex < 0)
			return html;
		var session = LoadThemes([theme]);
		var runtime = session.Expand(session.GetTemplate(template));
		return html[..runtimeIndex] + runtime + html[(runtimeIndex + marker.Length)..].Replace(marker, string.Empty, StringComparison.Ordinal);
	}

	private ThemeSession LoadThemes(IReadOnlyList<string> themes) {
		var key = string.Join("\0", themes);
		if (_sessions.TryGetValue(key, out var session))
			return session;
		var options = RenderingContext.Options;
		session = _snapshot.CreateSession(themes, options.Environment, options.Mode, options.AssetBaseUrl, options.ThemeHosting);
		_sessions.Add(key, session);
		foreach (var asset in session.Assets)
			_assets.TryAdd(asset.RelativePath, asset);
		SuppressFormatting |= session.SuppressFormatting;
		return session;
	}

	// The header goes after the document type declaration, which must stay first for the browser to keep the document's mode, and each part
	// takes a line of its own, with the line endings of the page.
	private static string AddDocumentHeaderAndFooter(string html, string header, string footer) {
		var newline = html.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
		header = header?.ReplaceLineEndings(newline);
		footer = footer?.ReplaceLineEndings(newline);
		if (!string.IsNullOrEmpty(header)) {
			var start = 0;
			while (start < html.Length && (html[start] == '\uFEFF' || char.IsWhiteSpace(html[start])))
				start++;
			var position = 0;
			if (string.Compare(html, start, "<!DOCTYPE", 0, 9, StringComparison.OrdinalIgnoreCase) == 0) {
				var end = html.IndexOf('>', start);
				position = end < 0 ? html.Length : end + 1;
				if (html.AsSpan(position).StartsWith(newline, StringComparison.Ordinal))
					position += newline.Length;
				else
					header = newline + header;
			}
			html = html[..position] + header + newline + html[position..];
		}
		if (!string.IsNullOrEmpty(footer))
			html += (html.EndsWith('\n') ? string.Empty : newline) + footer + newline;
		return html;
	}

	private static string CssUrl(string value)
		=> (value ?? string.Empty).Replace("\\", "%5C").Replace("'", "%27").Replace("\r", "%0D").Replace("\n", "%0A").Replace("\f", "%0C");

	#endregion

	#region Inner Classes

	protected class RenderTokens : Dictionary<string, object> {

		public RenderTokens() {
			this["object_id"] = string.Empty;
			this["object_type"] = "misc";
			this["type"] = string.Empty;
		}

		public RenderTokens(VisualNode node)
			: this(ExtractTokens(node)) {
			this.Node = node;
		}

		public RenderTokens(Metadata metadata)
			: this(ExtractTokens(metadata)) {
		}

		public RenderTokens(IEnumerable<KeyValuePair<string, object>> values)
			: base(values, StringComparer.Ordinal) {
		}

		public VisualNode Node { get; }

		private static string GetNodeType(VisualNode node) => node switch {
			DocumentBlock => "page",
			ParagraphBlock => "paragraph",
			HeadingBlock item => "heading-" + item.Level,
			QuoteBlock => "quote",
			CalloutBlock => "callout",
			ToDoBlock => "to-do",
			ToggleBlock => "toggle",
			TabsBlock => "tabs",
			TabBlock => "tab",
			CodeBlock => "code",
			EquationBlock => "equation",
			DividerBlock => "divider",
			ListBlock item => item.Type == ListType.Numbered ? "numbered-list" : "bulleted-list",
			ListItemBlock => "list-item",
			ColumnListBlock => "column-list",
			ColumnBlock => "column",
			TableBlock => "table",
			TableRowBlock => "table-row",
			TableCellBlock => "table-cell",
			MediaBlock item => item.Type.ToString().ToLowerInvariant(),
			DatabaseBlock => "database",
			ReferenceBlock => "reference",
			BreadcrumbBlock => "breadcrumb",
			TableOfContentsBlock => "table-of-contents",
			UnsupportedBlock item => item.Type,
			RawHtmlBlock => "html",
			TemplateBlock => "template",
			FormBlock => "form",
			FormSectionBlock => "form-section",
			FormFieldBlock => "form-field",
			_ => "group"
		};

		public static IEnumerable<KeyValuePair<string, object>> ExtractTokens(VisualNode node) {
			foreach (var token in ExtractTokens(node.Metadata))
				yield return token.Key == "type" ? new("type", HtmlEncodeText(node.Metadata.Type ?? GetNodeType(node))) : token;
		}

		public static IEnumerable<KeyValuePair<string, object>> ExtractTokens(Metadata metadata) {
			yield return new("object_id", HtmlEncodeText(metadata.Anchor ?? metadata.SourceId ?? string.Empty));
			yield return new("source_id", HtmlEncodeText(metadata.SourceId ?? string.Empty));
			yield return new("object_type", HtmlEncodeText(metadata.ObjectType));
			yield return new("type", HtmlEncodeText(metadata.Type ?? string.Empty));
		}
	}

	#endregion
}
