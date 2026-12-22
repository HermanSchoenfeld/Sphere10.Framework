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
/// <summary>The chart of a chart view.</summary>
public sealed record Chart {

	/// <summary>The kind of chart.</summary>
	[XmlAttribute("type"), DefaultValue(ChartType.Column)]
	public ChartType Type { get; init; }

	/// <summary>The categories along the chart, in order.</summary>
	[XmlArray("Categories"), XmlArrayItem("Category")]
	public string[] Categories { get; init; } = [];

	public bool ShouldSerializeCategories() => Categories is { Length: > 0 };

	/// <summary>The series, in order.</summary>
	[XmlElement("Series")]
	public Series[] Series { get; init; } = [];

	/// <summary>The figure a number chart shows.</summary>
	[XmlAttribute("figure"), DefaultValue("")]
	public string Figure { get; init; } = "";

	/// <summary>The chart's caption, or null.</summary>
	[XmlAttribute("caption")]
	public string Caption { get; init; }

	/// <summary>The title of the category axis, or null.</summary>
	[XmlAttribute("categoryAxisTitle")]
	public string CategoryAxisTitle { get; init; }

	/// <summary>The title of the value axis, or null.</summary>
	[XmlAttribute("valueAxisTitle")]
	public string ValueAxisTitle { get; init; }

	/// <summary>Whether the series are stacked.</summary>
	[XmlAttribute("stacked"), DefaultValue(false)]
	public bool Stacked { get; init; }

	/// <summary>Whether lines are smooth.</summary>
	[XmlAttribute("smooth"), DefaultValue(false)]
	public bool Smooth { get; init; }

	/// <summary>Whether the area under a line is filled.</summary>
	[XmlAttribute("fillArea"), DefaultValue(false)]
	public bool FillArea { get; init; }

	/// <summary>Whether values are written on the chart.</summary>
	[XmlAttribute("showDataLabels"), DefaultValue(false)]
	public bool ShowDataLabels { get; init; }

	/// <summary>Whether the legend is shown.</summary>
	[XmlAttribute("showLegend"), DefaultValue(false)]
	public bool ShowLegend { get; init; }

	/// <summary>The lowest value of the value axis. <see cref="double.NaN"/> leaves it to the chart.</summary>
	[XmlAttribute("valueAxisMinimum")]
	public double ValueAxisMinimum { get; init; } = double.NaN;

	/// <summary>The highest value of the value axis. <see cref="double.NaN"/> leaves it to the chart.</summary>
	[XmlAttribute("valueAxisMaximum")]
	public double ValueAxisMaximum { get; init; } = double.NaN;

	/// <summary>The chart's height, in CSS pixels. 0 leaves it to the theme.</summary>
	[XmlAttribute("height"), DefaultValue(0)]
	public int Height { get; init; }

	public bool ShouldSerializeValueAxisMinimum() => !double.IsNaN(ValueAxisMinimum);

	public bool ShouldSerializeValueAxisMaximum() => !double.IsNaN(ValueAxisMaximum);
}