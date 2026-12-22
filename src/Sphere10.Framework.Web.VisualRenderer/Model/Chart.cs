// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// What a chart view draws. The figures are counted and summed by whoever builds the model, so a renderer only draws them.
/// </summary>
public sealed record DatabaseChart {

	/// <summary>The kind of chart.</summary>
	public DatabaseChartType Type { get; init; }

	/// <summary>The labels along the category axis, or of the slices of a donut, in order.</summary>
	public string[] Categories { get; init; } = Array.Empty<string>();

	/// <summary>The series drawn, each with one figure per category. A chart that is not stacked or split has one.</summary>
	public DatabaseChartSeries[] Series { get; init; } = Array.Empty<DatabaseChartSeries>();

	/// <summary>The single figure of a <see cref="DatabaseChartType.Number"/> chart, as it is to be shown.</summary>
	public string Figure { get; init; } = "";

	/// <summary>The text under the chart, or null.</summary>
	public string Caption { get; init; }

	/// <summary>The title of the category axis, or null to show none.</summary>
	public string CategoryAxisTitle { get; init; }

	/// <summary>The title of the value axis, or null to show none.</summary>
	public string ValueAxisTitle { get; init; }

	/// <summary>Whether several series are stacked on each other instead of standing side by side.</summary>
	public bool Stacked { get; init; }

	/// <summary>Whether a line is drawn as a curve.</summary>
	public bool Smooth { get; init; }

	/// <summary>Whether the area under a line is filled.</summary>
	public bool FillArea { get; init; }

	/// <summary>Whether each figure is written at its bar, point or slice.</summary>
	public bool ShowDataLabels { get; init; }

	/// <summary>Whether the legend is shown.</summary>
	public bool ShowLegend { get; init; }

	/// <summary>The lowest value of the value axis, or null to let the chart decide.</summary>
	public double? ValueAxisMinimum { get; init; }

	/// <summary>The highest value of the value axis, or null to let the chart decide.</summary>
	public double? ValueAxisMaximum { get; init; }

	/// <summary>The height of the chart in CSS pixels, or null for the theme's own.</summary>
	public int? Height { get; init; }
}
