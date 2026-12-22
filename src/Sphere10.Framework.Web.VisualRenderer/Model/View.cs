// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Xml.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer;
/// <summary>One view of a database: a table, a board, a gallery, a list, a calendar, a timeline, a chart, a map, a form or a dashboard.</summary>
public sealed record View {

	/// <summary>Identifies the view.</summary>
	[XmlAttribute("key"), DefaultValue("")]
	public string Key { get; init; } = "";

	/// <summary>The view's name.</summary>
	[XmlAttribute("name"), DefaultValue("")]
	public string Name { get; init; } = "";

	/// <summary>How the view shows the records.</summary>
	[XmlAttribute("layout"), DefaultValue(ViewLayout.Table)]
	public ViewLayout Layout { get; init; }

	/// <summary>The source whose records the view shows, or null for the database's own.</summary>
	[XmlAttribute("source")]
	public string Source { get; init; }

	/// <summary>The properties the view shows, in order, or null for all.</summary>
	[XmlArray("Columns"), XmlArrayItem("Column")]
	public ViewColumn[] Columns { get; init; }

	/// <summary>The keys of the records the view shows, in order, or null for all.</summary>
	[XmlAttribute("rows")]
	public string[] Rows { get; init; }

	/// <summary>The groups of a grouped view.</summary>
	[XmlArray("Groups"), XmlArrayItem("Group")]
	public ViewGroup[] Groups { get; init; } = [];

	/// <summary>Whether a table wraps the text of its cells.</summary>
	[XmlAttribute("wrapCells"), DefaultValue(false)]
	public bool WrapCells { get; init; }

	/// <summary>How a board or a gallery draws its cards.</summary>
	[XmlElement("Card")]
	public DatabaseCard Card { get; init; }

	/// <summary>The date property of a calendar or a timeline.</summary>
	[XmlAttribute("dateColumn")]
	public string DateColumn { get; init; }

	/// <summary>The property where a timeline's bars end.</summary>
	[XmlAttribute("endDateColumn")]
	public string EndDateColumn { get; init; }

	/// <summary>The scale of a timeline.</summary>
	[XmlAttribute("timelineScale"), DefaultValue(TimelineScale.Month)]
	public TimelineScale TimelineScale { get; init; } = TimelineScale.Month;

	/// <summary>Whether a calendar shows a week rather than a month.</summary>
	[XmlAttribute("weekCalendar"), DefaultValue(false)]
	public bool WeekCalendar { get; init; }

	/// <summary>Whether a calendar shows weekends.</summary>
	[XmlAttribute("showWeekends"), DefaultValue(true)]
	public bool ShowWeekends { get; init; } = true;

	/// <summary>The place property of a map.</summary>
	[XmlAttribute("placeColumn")]
	public string PlaceColumn { get; init; }

	/// <summary>The chart of a chart view.</summary>
	[XmlElement("Chart")]
	public Chart Chart { get; init; }

	/// <summary>The rows of a dashboard.</summary>
	[XmlArray("Dashboard"), XmlArrayItem("Row")]
	public DatabaseDashboardRow[] Dashboard { get; init; } = [];

	/// <summary>Whether the view is a widget of a dashboard rather than a tab of its own.</summary>
	[XmlAttribute("widget"), DefaultValue(false)]
	public bool Widget { get; init; }

	/// <summary>The address of the view in its source, or null.</summary>
	[XmlAttribute("url")]
	public string Url { get; init; }

	public bool ShouldSerializeRows() => Rows is { Length: > 0 };

	public bool ShouldSerializeGroups() => Groups is { Length: > 0 };

	public bool ShouldSerializeDashboard() => Dashboard is { Length: > 0 };
}