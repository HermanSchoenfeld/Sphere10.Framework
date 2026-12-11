// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>How a view of a database lays its rows out.</summary>
public enum DatabaseViewLayout {

	/// <summary>A grid with a row per record and a column per property.</summary>
	Table,

	/// <summary>Columns of cards, one column per group.</summary>
	Board,

	/// <summary>A grid of cards.</summary>
	Gallery,

	/// <summary>One line per record: its title, then the properties shown.</summary>
	List,

	/// <summary>The records on the days of a calendar.</summary>
	Calendar,

	/// <summary>The records as bars along a time axis, as in a Gantt chart.</summary>
	Timeline,

	/// <summary>A chart of the records, or a single figure.</summary>
	Chart,

	/// <summary>The records as places.</summary>
	Map,

	/// <summary>A form that adds a record. A rendered page shows what it asks without accepting answers.</summary>
	Form,

	/// <summary>Rows of other views side by side.</summary>
	Dashboard
}
