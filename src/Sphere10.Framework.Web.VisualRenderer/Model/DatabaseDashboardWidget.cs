// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A view placed in a row of a dashboard.</summary>
public sealed record DatabaseDashboardWidget {

	/// <summary>The key of the <see cref="DatabaseView"/> shown, a view of the same database.</summary>
	public string View { get; init; } = "";

	/// <summary>How many of the row's twelve columns the view takes, or null to share the row evenly.</summary>
	public int? Width { get; init; }
}
