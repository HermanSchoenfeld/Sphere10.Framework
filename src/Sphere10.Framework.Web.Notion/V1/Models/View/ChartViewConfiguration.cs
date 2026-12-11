// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The configuration of a chart view.</summary>
public class ChartViewConfiguration : ViewConfiguration {

	/// <inheritdoc />
	public override string Type => ViewType.ChartValue;

	/// <summary>The kind of chart: <c>column</c>, <c>bar</c>, <c>line</c>, <c>donut</c> or <c>number</c>.</summary>
	[JsonProperty("chart_type")]
	public string ChartType { get; set; }

	/// <summary>The property whose values are the categories of the chart, and how they are grouped and ordered.</summary>
	[JsonProperty("x_axis")]
	public ViewGroupBy XAxis { get; set; }

	/// <summary>What is counted or calculated for each category.</summary>
	[JsonProperty("y_axis")]
	public ViewChartAggregation YAxis { get; set; }

	/// <summary>The ID of the property of the category axis.</summary>
	[JsonProperty("x_axis_property_id")]
	public string XAxisPropertyId { get; set; }

	/// <summary>The ID of the property of the value axis.</summary>
	[JsonProperty("y_axis_property_id")]
	public string YAxisPropertyId { get; set; }

	/// <summary>What a <c>number</c> chart counts or calculates.</summary>
	[JsonProperty("value")]
	public ViewChartAggregation Value { get; set; }

	/// <summary>The property whose values split each category into stacked or neighbouring parts, or null for one series.</summary>
	[JsonProperty("stack_by")]
	public ViewGroupBy StackBy { get; set; }

	/// <summary>The order of the categories: <c>manual</c>, <c>x_ascending</c>, <c>x_descending</c>, <c>y_ascending</c> or <c>y_descending</c>.</summary>
	[JsonProperty("sort")]
	public string Sort { get; set; }

	/// <summary>The colours of the chart: a colour name, <c>auto</c> or <c>colorful</c>.</summary>
	[JsonProperty("color_theme")]
	public string ColorTheme { get; set; }

	/// <summary>The height of the chart: <c>small</c>, <c>medium</c>, <c>large</c> or <c>extra_large</c>.</summary>
	[JsonProperty("height")]
	public string Height { get; set; }

	/// <summary>Whether a category without pages is left out.</summary>
	[JsonProperty("hide_empty_groups")]
	public bool? HideEmptyGroups { get; set; }

	/// <summary>Where the legend stands: <c>off</c>, <c>bottom</c> or <c>side</c>.</summary>
	[JsonProperty("legend_position")]
	public string LegendPosition { get; set; }

	/// <summary>Whether each figure is written at its bar, point or slice.</summary>
	[JsonProperty("show_data_labels")]
	public bool? ShowDataLabels { get; set; }

	/// <summary>Whether a bar is coloured by its value.</summary>
	[JsonProperty("color_by_value")]
	public bool? ColorByValue { get; set; }

	/// <summary>Which axes are titled: <c>none</c>, <c>x_axis</c>, <c>y_axis</c> or <c>both</c>.</summary>
	[JsonProperty("axis_labels")]
	public string AxisLabels { get; set; }

	/// <summary>Which grid lines are drawn: <c>none</c>, <c>horizontal</c>, <c>vertical</c> or <c>both</c>.</summary>
	[JsonProperty("grid_lines")]
	public string GridLines { get; set; }

	/// <summary>The lowest value of the value axis, or null to let the chart decide.</summary>
	[JsonProperty("y_axis_min")]
	public double? YAxisMin { get; set; }

	/// <summary>The highest value of the value axis, or null to let the chart decide.</summary>
	[JsonProperty("y_axis_max")]
	public double? YAxisMax { get; set; }

	/// <summary>Lines drawn across the chart at fixed values.</summary>
	[JsonProperty("reference_lines")]
	public ViewChartReferenceLine[] ReferenceLines { get; set; }

	/// <summary>The text under the chart.</summary>
	[JsonProperty("caption")]
	public string Caption { get; set; }

	/// <summary>Whether a line adds each value to those before it.</summary>
	[JsonProperty("cumulative")]
	public bool? Cumulative { get; set; }

	/// <summary>Whether a line is drawn as a curve.</summary>
	[JsonProperty("smooth_line")]
	public bool? SmoothLine { get; set; }

	/// <summary>Whether the area under a line is left empty.</summary>
	[JsonProperty("hide_line_fill_area")]
	public bool? HideLineFillArea { get; set; }

	/// <summary>How the parts of a split column or bar stand: <c>normal</c> (stacked), <c>percent</c> or <c>side_by_side</c>.</summary>
	[JsonProperty("group_style")]
	public string GroupStyle { get; set; }

	/// <summary>What is written at the slices of a donut: <c>none</c>, <c>value</c>, <c>name</c> or <c>name_and_value</c>.</summary>
	[JsonProperty("donut_labels")]
	public string DonutLabels { get; set; }

	/// <summary>Whether a <c>number</c> chart hides its title.</summary>
	[JsonProperty("hide_title")]
	public bool? HideTitle { get; set; }
}
