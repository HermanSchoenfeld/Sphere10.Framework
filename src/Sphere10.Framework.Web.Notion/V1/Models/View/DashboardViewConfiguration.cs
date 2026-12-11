// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The configuration of a dashboard view, which places other views in rows. Notion returns it and does not take it.</summary>
public class DashboardViewConfiguration : ViewConfiguration {

	/// <inheritdoc />
	public override string Type => ViewType.DashboardValue;

	/// <summary>The rows of the dashboard, from top to bottom.</summary>
	[JsonProperty("rows")]
	public ViewDashboardRow[] Rows { get; set; }
}
