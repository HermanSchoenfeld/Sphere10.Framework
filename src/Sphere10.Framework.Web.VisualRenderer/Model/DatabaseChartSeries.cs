// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>One series of a chart.</summary>
public sealed record DatabaseChartSeries {

	/// <summary>The name of the series in the legend.</summary>
	public string Label { get; init; } = "";

	/// <summary>The colour of the series, or <see cref="Color.Default"/> to let the theme choose.</summary>
	public Color Color { get; init; }

	/// <summary>One figure per category of the chart, in the order of <see cref="DatabaseChart.Categories"/>. Null where there is none.</summary>
	public double?[] Values { get; init; } = Array.Empty<double?>();
}
