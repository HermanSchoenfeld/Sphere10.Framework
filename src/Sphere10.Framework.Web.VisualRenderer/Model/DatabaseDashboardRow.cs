// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>One row of a dashboard: views side by side.</summary>
public sealed record DatabaseDashboardRow {

	/// <summary>The views in the row, from left to right.</summary>
	public DatabaseDashboardWidget[] Widgets { get; init; } = Array.Empty<DatabaseDashboardWidget>();

	/// <summary>The height of the row in CSS pixels, or null to fit its views.</summary>
	public int? Height { get; init; }
}
