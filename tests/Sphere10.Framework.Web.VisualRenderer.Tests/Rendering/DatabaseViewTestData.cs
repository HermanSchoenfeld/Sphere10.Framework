// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;
using System.Linq;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// A database of projects with a view of every layout, which the tests of database views and the demonstration pages share. Its
/// figures are counted here, as an application counts them before it hands a chart to the renderer.
/// </summary>
internal static class DatabaseViewTestData {

	/// <summary>The day the first project starts on. Every other date is counted from it, so the data is the same on every run.</summary>
	private static readonly DateTimeOffset _firstDay = new(2026, 11, 16, 0, 0, 0, TimeSpan.Zero);

	/// <summary>The states a project goes through, in their order, with the colour of each.</summary>
	private static readonly Choice[] _statuses = [
		new() { Label = "Not started", Color = Color.Gray },
		new() { Label = "In progress", Color = Color.Blue },
		new() { Label = "In review", Color = Color.Yellow },
		new() { Label = "Done", Color = Color.Green }
	];

	/// <summary>The kinds of work a project involves, with the colour of each.</summary>
	private static readonly Choice[] _tags = [
		new() { Label = "Design", Color = Color.Purple },
		new() { Label = "Research", Color = Color.Orange },
		new() { Label = "Engineering", Color = Color.Blue },
		new() { Label = "Operations", Color = Color.Brown },
		new() { Label = "Community", Color = Color.Pink }
	];

	/// <summary>The people who own the projects.</summary>
	private static readonly Person[] _people = [
		new() { Name = "Amelia Hart", Email = "amelia.hart@example.test" },
		new() { Name = "Noah Keane", Email = "noah.keane@example.test" },
		new() { Name = "Priya Raman", Email = "priya.raman@example.test" },
		new() { Name = "Lucas Meyer", Email = "lucas.meyer@example.test" },
		new() { Name = "Sofia Alvarez", Email = "sofia.alvarez@example.test" }
	];

	/// <summary>The places the projects are in.</summary>
	private static readonly PlaceValue[] _places = [
		new() { Name = "Sydney", Address = "Circular Quay, New South Wales", Latitude = -33.8610, Longitude = 151.2110 },
		new() { Name = "Brisbane", Address = "South Bank, Queensland", Latitude = -27.4748, Longitude = 153.0170 },
		new() { Name = "Melbourne", Address = "Docklands, Victoria", Latitude = -37.8170, Longitude = 144.9460 },
		new() { Name = "Perth", Address = "Elizabeth Quay, Western Australia", Latitude = -31.9580, Longitude = 115.8570 },
		new() { Name = "Adelaide", Address = "North Terrace, South Australia", Latitude = -34.9210, Longitude = 138.5990 },
		new() { Name = "Hobart", Address = "Sullivans Cove, Tasmania", Latitude = -42.8860, Longitude = 147.3320 },
		new() { Name = "Darwin", Address = "Stokes Hill Wharf, Northern Territory", Latitude = -12.4710, Longitude = 130.8480 },
		new() { Name = "Canberra", Address = "Lake Burley Griffin, Australian Capital Territory", Latitude = -35.2940, Longitude = 149.1270 },
		new() { Name = "Auckland", Address = "Wynyard Quarter", Latitude = -36.8410, Longitude = 174.7570 },
		new() { Name = "Wellington", Address = "Lambton Harbour", Latitude = -41.2850, Longitude = 174.7790 }
	];

	/// <summary>
	/// The projects: title, emoji, state, kinds of work, the day it starts counted from the first day, its length in days, its owner,
	/// its budget in thousands and its place. A project without a start has no dates, and one without a place has none.
	/// </summary>
	private static readonly Project[] _projects = [
		new("Harbour ferry wharf renewal", "⛴️", 1, [2, 3], 0, 34, 0, 480, 0),
		new("Riverside cycleway upgrade", "🚲", 1, [0, 2], 3, 21, 1, 220, 1),
		new("Tram depot solar roof", "☀️", 2, [2], 7, 18, 2, 310, 2),
		new("Quay lighting replacement", "💡", 3, [2, 3], -6, 10, 3, 95, 3),
		new("Museum archive digitisation", "🗄️", 1, [1], 10, 45, 4, 150, 4),
		new("Waterfront wayfinding signs", "🪧", 0, [0, 4], 24, 14, 0, 60, 5),
		new("Wharf precinct night market", "🏮", 0, [4], 31, 3, 1, 35, 6),
		new("Lake foreshore planting", "🌿", 2, [3, 4], 5, 12, 2, 48, 7),
		new("Harbour bridge inspection", "🌉", 3, [2], -10, 6, 3, 120, 8),
		new("Ferry timetable redesign", "🗓️", 1, [0, 1], 12, 16, 4, 42, 9),
		new("Stormwater sensor network", "📡", 1, [1, 2], 14, 40, 0, 265, 0),
		new("Library reading room refit", "📚", 2, [0], 18, 9, 1, 88, 1),
		new("Station accessibility audit", "♿", 3, [1, 3], -3, 8, 2, 30, 2),
		new("Coastal path resurfacing", "🛤️", 0, [2, 3], 38, 20, 3, 175, 3),
		new("Public art commission", "🎨", 0, [0, 4], 45, 30, 4, 110, 4),
		new("Depot fleet electrification", "🔌", 1, [2, 3], 20, 55, 0, 640, 5),
		new("Visitor survey", "📝", 3, [1, 4], -8, 5, 1, 12, null),
		new("Open data portal", "🧮", 2, [1, 2], 9, 26, 2, 98, null),
		new("Emergency signage review", "🚨", 1, [0, 3], 22, 7, 3, 18, 6),
		new("Playground shade sails", "⛱️", 3, [3], -2, 4, 4, 27, 7),
		new("Seawall condition survey", "🌊", 2, [1, 2], 16, 11, 0, 76, 8),
		new("Cable car feasibility study", "🚡", 0, [1], 50, 35, 1, 140, 9),
		new("Community workshop series", "🧑‍🤝‍🧑", 1, [4], 27, 1, 2, 9, 0),
		new("Annual maintenance plan", "🧰", 0, [3], null, 0, 3, null, null),
		new("Heritage tram restoration", "🚋", 1, [0, 2], 2, 60, 4, 205, 2)
	];

	/// <summary>Returns the address of a stock photograph. A number always gives the same photograph.</summary>
	/// <param name="seed">The number of the photograph.</param>
	public static string CreateImageUrl(int seed)
		=> $"https://picsum.photos/seed/{seed}/640/400";

	/// <summary>Creates the database of projects, with a view of every layout and a second source that holds the team.</summary>
	public static DatabaseBlock CreateDatabase() {
		// A view names its rows by their keys, so the groups and figures are worked out from the same rows.
		var rows = _projects.Select(CreateRow).ToArray();
		var groups = _statuses.Select((status, index) => new DatabaseViewGroup {
			Label = status.Label,
			Color = status.Color,
			Rows = rows.Where((_, row) => _projects[row].Status == index).Select(row => row.Key).ToArray()
		}).ToArray();
		DatabaseViewColumn[] summary = [new() { Key = "name" }, new() { Key = "status" }, new() { Key = "dates" }, new() { Key = "owner" }];
		DatabaseViewColumn[] card = [new() { Key = "name" }, new() { Key = "status" }, new() { Key = "tags" }, new() { Key = "owner" }];
		return new DatabaseBlock {
			Metadata = new Metadata { SourceId = "projects", Anchor = "projects" },
			Title = "Harbour city projects",
			Icon = new Icon { Emoji = "🏙️" },
			Columns = [
				new DatabaseColumn { Key = "name", Label = "Name", Type = "title", IsTitle = true },
				new DatabaseColumn { Key = "status", Label = "Status", Type = "status" },
				new DatabaseColumn { Key = "tags", Label = "Tags", Type = "multi_select" },
				new DatabaseColumn { Key = "dates", Label = "Dates", Type = "date" },
				new DatabaseColumn { Key = "due", Label = "Due", Type = "date" },
				new DatabaseColumn { Key = "owner", Label = "Owner", Type = "people" },
				new DatabaseColumn { Key = "budget", Label = "Budget ($k)", Type = "number" },
				new DatabaseColumn { Key = "approved", Label = "Approved", Type = "checkbox" },
				new DatabaseColumn { Key = "files", Label = "Files", Type = "files" },
				new DatabaseColumn { Key = "place", Label = "Place", Type = "place" },
				new DatabaseColumn { Key = "site", Label = "Site", Type = "url" },
				new DatabaseColumn { Key = "notes", Label = "Notes", Type = "text" }
			],
			Rows = rows,
			Sources = [CreateTeam()],
			Views = [
				new DatabaseView {
					Key = "table",
					Name = "All projects",
					Layout = DatabaseViewLayout.Table,
					Columns = [
						new() { Key = "name", Width = 260 },
						new() { Key = "status", Width = 120 },
						new() { Key = "tags", Width = 200 },
						new() { Key = "dates", Width = 210 },
						new() { Key = "owner", Width = 140 },
						new() { Key = "budget", Width = 100 },
						new() { Key = "approved", Width = 90 },
						new() { Key = "files", Width = 150 },
						new() { Key = "place", Width = 260 },
						new() { Key = "site", Width = 120 },
						new() { Key = "notes", Width = 280, Wrap = true }
					]
				},
				new DatabaseView {
					Key = "by-status",
					Name = "By status",
					Layout = DatabaseViewLayout.Table,
					Groups = groups,
					WrapCells = true,
					Columns = [
						new() { Key = "name", Width = 280 },
						new() { Key = "tags" },
						new() { Key = "dates" },
						new() { Key = "owner" },
						new() { Key = "budget", Width = 110 }
					]
				},
				new DatabaseView { Key = "list", Name = "List", Layout = DatabaseViewLayout.List, Columns = [.. summary, new() { Key = "approved" }] },
				new DatabaseView {
					Key = "list-by-status",
					Name = "List by status",
					Layout = DatabaseViewLayout.List,
					Groups = groups,
					Columns = [new() { Key = "name" }, new() { Key = "tags" }, new() { Key = "place" }]
				},
				new DatabaseView {
					Key = "gallery",
					Name = "Gallery",
					Layout = DatabaseViewLayout.Gallery,
					Columns = card,
					Card = new DatabaseCard { Cover = DatabaseCardCover.PageCover }
				},
				new DatabaseView {
					Key = "gallery-content",
					Name = "Small cards",
					Layout = DatabaseViewLayout.Gallery,
					Columns = [new() { Key = "name" }, new() { Key = "status" }],
					Card = new DatabaseCard { Cover = DatabaseCardCover.PageContent, Size = DatabaseCardSize.Small, Compact = true }
				},
				new DatabaseView {
					Key = "gallery-files",
					Name = "Large cards",
					Layout = DatabaseViewLayout.Gallery,
					Columns = [.. card, new() { Key = "dates" }, new() { Key = "budget" }],
					Card = new DatabaseCard { Cover = DatabaseCardCover.Column, CoverColumn = "files", Size = DatabaseCardSize.Large, FitCover = true }
				},
				new DatabaseView {
					Key = "gallery-plain",
					Name = "Cards without covers",
					Layout = DatabaseViewLayout.Gallery,
					Groups = groups,
					Columns = [new() { Key = "name" }, new() { Key = "tags" }, new() { Key = "approved" }, new() { Key = "site" }],
					Card = new DatabaseCard { Cover = DatabaseCardCover.None, Compact = true }
				},
				new DatabaseView {
					Key = "board",
					Name = "Board",
					Layout = DatabaseViewLayout.Board,
					Groups = groups,
					Columns = [new() { Key = "name" }, new() { Key = "tags" }, new() { Key = "owner" }, new() { Key = "dates" }],
					Card = new DatabaseCard { Cover = DatabaseCardCover.PageCover, Size = DatabaseCardSize.Small }
				},
				new DatabaseView { Key = "calendar", Name = "Calendar", Layout = DatabaseViewLayout.Calendar, DateColumn = "dates", Columns = summary },
				new DatabaseView {
					Key = "calendar-week",
					Name = "Week",
					Layout = DatabaseViewLayout.Calendar,
					DateColumn = "due",
					WeekCalendar = true,
					ShowWeekends = false,
					Columns = [new() { Key = "name" }, new() { Key = "due" }, new() { Key = "owner" }]
				},
				new DatabaseView {
					Key = "timeline",
					Name = "Timeline",
					Layout = DatabaseViewLayout.Timeline,
					DateColumn = "dates",
					Groups = groups,
					TimelineScale = DatabaseTimelineScale.Month,
					Columns = summary
				},
				new DatabaseView {
					Key = "timeline-due",
					Name = "Start to due",
					Layout = DatabaseViewLayout.Timeline,
					DateColumn = "dates",
					EndDateColumn = "due",
					TimelineScale = DatabaseTimelineScale.Week,
					Rows = rows.Take(10).Select(row => row.Key).ToArray(),
					Columns = [new() { Key = "name" }, new() { Key = "dates" }, new() { Key = "due" }]
				},
				new DatabaseView {
					Key = "chart-column",
					Name = "Projects by status",
					Layout = DatabaseViewLayout.Chart,
					Chart = new DatabaseChart {
						Type = DatabaseChartType.Column,
						Categories = _statuses.Select(status => status.Label).ToArray(),
						Series = [new DatabaseChartSeries {
							Label = "Projects",
							Color = Color.Blue,
							Values = groups.Select(group => (double?)group.Rows.Length).ToArray()
						}],
						CategoryAxisTitle = "Status",
						ValueAxisTitle = "Projects",
						ShowDataLabels = true,
						Caption = "Projects by status"
					}
				},
				new DatabaseView {
					Key = "chart-bar",
					Name = "Budget by owner",
					Layout = DatabaseViewLayout.Chart,
					Chart = new DatabaseChart {
						Type = DatabaseChartType.Bar,
						Categories = _people.Select(person => person.Name).ToArray(),
						Series = [
							.. _statuses.Select((status, state) => new DatabaseChartSeries {
								Label = status.Label,
								Color = status.Color,
								Values = _people.Select((_, owner) => (double?)_projects.Where(
									project => project.Owner == owner && project.Status == state
								).Sum(project => project.Budget ?? 0)).ToArray()
							})
						],
						CategoryAxisTitle = "Owner",
						ValueAxisTitle = "Budget ($k)",
						Stacked = true,
						ShowLegend = true,
						Height = 360,
						Caption = "Budget by owner and status"
					}
				},
				new DatabaseView {
					Key = "chart-line",
					Name = "Budget over time",
					Layout = DatabaseViewLayout.Chart,
					Chart = new DatabaseChart {
						Type = DatabaseChartType.Line,
						Categories = Enumerable.Range(0, 8).Select(week => _firstDay.AddDays(week * 7).ToString("d MMM", CultureInfo.InvariantCulture)).ToArray(),
						Series = [
							new DatabaseChartSeries {
								Label = "Committed",
								Color = Color.Purple,
								Values = Enumerable.Range(0, 8).Select(week => (double?)SumBudget(week, project => true)).ToArray()
							},
							new DatabaseChartSeries {
								Label = "Under way",
								Color = Color.Green,
								Values = Enumerable.Range(0, 8).Select(week => (double?)SumBudget(week, project => project.Status is 1 or 2)).ToArray()
							}
						],
						CategoryAxisTitle = "Week starting",
						ValueAxisTitle = "Budget ($k)",
						Smooth = true,
						FillArea = true,
						ShowLegend = true,
						ValueAxisMinimum = 0,
						Caption = "Budget of the projects started by each week"
					}
				},
				new DatabaseView {
					Key = "chart-donut",
					Name = "Work by tag",
					Layout = DatabaseViewLayout.Chart,
					Chart = new DatabaseChart {
						Type = DatabaseChartType.Donut,
						Categories = _tags.Select(tag => tag.Label).ToArray(),
						Series = [new DatabaseChartSeries {
							Label = "Projects",
							Values = _tags.Select((_, tag) => (double?)_projects.Count(project => project.Tags.Contains(tag))).ToArray()
						}],
						ShowLegend = true,
						Caption = "Projects by kind of work"
					}
				},
				new DatabaseView {
					Key = "chart-number",
					Name = "Total budget",
					Layout = DatabaseViewLayout.Chart,
					Chart = new DatabaseChart {
						Type = DatabaseChartType.Number,
						Figure = string.Create(CultureInfo.InvariantCulture, $"${_projects.Sum(project => project.Budget ?? 0):#,0}k"),
						Caption = "Total budget"
					}
				},
				new DatabaseView {
					Key = "map",
					Name = "Map",
					Layout = DatabaseViewLayout.Map,
					PlaceColumn = "place",
					Columns = [new() { Key = "name" }, new() { Key = "place" }, new() { Key = "status" }]
				},
				new DatabaseView {
					Key = "form",
					Name = "Propose a project",
					Layout = DatabaseViewLayout.Form,
					Url = "https://example.test/forms/propose-a-project",
					Columns = [
						new() { Key = "name" },
						new() { Key = "dates" },
						new() { Key = "budget" },
						new() { Key = "approved" },
						new() { Key = "site" },
						new() { Key = "notes" }
					]
				},
				new DatabaseView { Key = "team", Name = "Team", Layout = DatabaseViewLayout.List, Source = "team" },
				new DatabaseView {
					Key = "dashboard",
					Name = "Dashboard",
					Layout = DatabaseViewLayout.Dashboard,
					Dashboard = [
						new DatabaseDashboardRow {
							Widgets = [
								new() { View = "count-open", Width = 3 },
								new() { View = "count-done", Width = 3 },
								new() { View = "chart-number", Width = 3 },
								new() { View = "count-team", Width = 3 }
							]
						},
						new DatabaseDashboardRow { Widgets = [new() { View = "chart-column", Width = 7 }, new() { View = "chart-donut", Width = 5 }] },
						new DatabaseDashboardRow { Height = 420, Widgets = [new() { View = "open-work", Width = 8 }, new() { View = "team", Width = 4 }] }
					]
				},
				new DatabaseView {
					Key = "count-open",
					Name = "Open",
					Layout = DatabaseViewLayout.Chart,
					IsWidget = true,
					Chart = new DatabaseChart {
						Type = DatabaseChartType.Number,
						Figure = _projects.Count(project => project.Status != 3).ToString(),
						Caption = "Open projects"
					}
				},
				new DatabaseView {
					Key = "count-done",
					Name = "Done",
					Layout = DatabaseViewLayout.Chart,
					IsWidget = true,
					Chart = new DatabaseChart {
						Type = DatabaseChartType.Number,
						Figure = _projects.Count(project => project.Status == 3).ToString(),
						Caption = "Projects done"
					}
				},
				new DatabaseView {
					Key = "count-team",
					Name = "People",
					Layout = DatabaseViewLayout.Chart,
					IsWidget = true,
					Chart = new DatabaseChart { Type = DatabaseChartType.Number, Figure = _people.Length.ToString(), Caption = "People in the team" }
				},
				new DatabaseView {
					Key = "open-work",
					Name = "Work under way",
					Layout = DatabaseViewLayout.Table,
					IsWidget = true,
					Rows = rows.Where((_, row) => _projects[row].Status is 1 or 2).Select(row => row.Key).ToArray(),
					Columns = [new() { Key = "name", Width = 240 }, new() { Key = "status" }, new() { Key = "owner" }, new() { Key = "dates" }]
				}
			]
		};
	}

	/// <summary>Creates the row of a project, with a value in every column of the database that the project has one for.</summary>
	/// <param name="project">The project.</param>
	/// <param name="index">The position of the project among the projects.</param>
	private static DatabaseRow CreateRow(Project project, int index) {
		// A project of one day has a single date, and a longer one a range.
		var number = index + 1;
		var start = project.Start is { } offset ? _firstDay.AddDays(offset) : (DateTimeOffset?)null;
		var dates = start == null
			? new DateValue()
			: new DateValue { Date = new Date { Start = start, End = project.Days > 1 ? start.Value.AddDays(project.Days - 1) : null, IncludeTime = false } };

		// Every third project has a brief beside its photograph, and every seventh has no files at all.
		var photograph = new MediaBlock { Type = MediaType.Image, Url = CreateImageUrl(300 + number), FileName = $"site-{number}.jpg", AltText = project.Title };
		var brief = new MediaBlock { Type = MediaType.Pdf, Url = $"https://example.test/files/brief-{number}.pdf", FileName = $"brief-{number}.pdf" };
		MediaBlock[] files = number % 7 == 0 ? [] : number % 3 == 0 ? [photograph, brief] : [photograph];

		// A project that has started is due a week after its last day, on every other project.
		var due = start == null || number % 2 == 0
			? new DateValue()
			: new DateValue { Date = new Date { Start = start.Value.AddDays(project.Days + 6), IncludeTime = false } };
		const string notes = "Works are staged so the public keeps access throughout, with night closures agreed a fortnight ahead.";
		return new DatabaseRow {
			Metadata = new Metadata { SourceId = $"project-{number}", ObjectType = "page", Type = "page" },
			Key = $"project-{number}",
			Title = project.Title,
			Url = $"https://example.test/projects/{number}",
			Icon = new Icon { Emoji = project.Emoji },
			CoverUrl = number % 6 == 0 ? null : CreateImageUrl(100 + number),
			ContentImageUrl = number % 5 == 0 ? null : CreateImageUrl(200 + number),
			Cells = [
				new TextValue { Text = [new TextInline { Text = project.Title }] },
				new ChoiceValue { Choices = [_statuses[project.Status]] },
				new ChoiceValue { Choices = project.Tags.Select(tag => _tags[tag]).ToArray() },
				dates,
				due,
				new PeopleValue { People = [_people[project.Owner]] },
				new NumberValue { Number = project.Budget },
				new BooleanValue { Boolean = project.Status > 0 },
				new FilesValue { Files = files },
				project.Place is { } place ? _places[place] : number % 2 == 0 ? new PlaceValue { Address = "Location to be confirmed" } : new EmptyValue(),
				number % 4 == 0 ? new EmptyValue() : new LinkValue { Url = $"https://example.test/sites/{number}", Label = "Site page" },
				number % 3 == 1 ? new TextValue { Text = [new TextInline { Text = notes }] } : new EmptyValue()
			]
		};
	}

	/// <summary>Creates the second source of the database: the team, with columns of its own.</summary>
	private static DatabaseSource CreateTeam()
		=> new() {
			Key = "team",
			Columns = [
				new DatabaseColumn { Key = "name", Label = "Name", Type = "title", IsTitle = true },
				new DatabaseColumn { Key = "email", Label = "E-mail", Type = "email" },
				new DatabaseColumn { Key = "projects", Label = "Projects", Type = "number" }
			],
			Rows = _people.Select((person, index) => new DatabaseRow {
				Key = $"person-{index + 1}",
				Title = person.Name,
				Icon = new Icon { Emoji = "👤" },
				Cells = [
					new TextValue { Text = [new TextInline { Text = person.Name }] },
					new LinkValue { Url = "mailto:" + person.Email, Label = person.Email },
					new NumberValue { Number = _projects.Count(project => project.Owner == index) }
				]
			}).ToArray()
		};

	/// <summary>Sums the budgets of the projects that have started by the end of a week.</summary>
	/// <param name="week">The week, counted from the first day.</param>
	/// <param name="include">Chooses the projects to count.</param>
	private static double SumBudget(int week, Func<Project, bool> include)
		=> _projects.Where(project => project.Start < (week + 1) * 7 && include(project)).Sum(project => project.Budget ?? 0);

	#region Inner Types

	/// <summary>A project of the database.</summary>
	/// <param name="Title">Its title.</param>
	/// <param name="Emoji">Its icon.</param>
	/// <param name="Status">The index of its state.</param>
	/// <param name="Tags">The indexes of the kinds of work it involves.</param>
	/// <param name="Start">The day it starts, counted from the first day, or null for a project without dates.</param>
	/// <param name="Days">Its length in days.</param>
	/// <param name="Owner">The index of its owner.</param>
	/// <param name="Budget">Its budget in thousands, or null when none is set.</param>
	/// <param name="Place">The index of its place, or null for a project without one.</param>
	private sealed record Project(string Title, string Emoji, int Status, int[] Tags, int? Start, int Days, int Owner, double? Budget, int? Place);

	#endregion
}
