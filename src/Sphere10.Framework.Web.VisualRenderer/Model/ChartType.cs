// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>The kind of chart a chart view draws.</summary>
public enum DatabaseChartType {

	/// <summary>Vertical bars.</summary>
	Column,

	/// <summary>Horizontal bars.</summary>
	Bar,

	/// <summary>A line through the figures.</summary>
	Line,

	/// <summary>A ring divided into slices.</summary>
	Donut,

	/// <summary>One figure.</summary>
	Number
}
