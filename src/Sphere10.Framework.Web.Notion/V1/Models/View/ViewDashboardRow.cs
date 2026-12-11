// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>One row of a dashboard view.</summary>
public class ViewDashboardRow {

	/// <summary>The ID of the row.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The views in the row, from left to right.</summary>
	[JsonProperty("widgets")]
	public ViewDashboardWidget[] Widgets { get; set; }

	/// <summary>The height of the row, in pixels.</summary>
	[JsonProperty("height")]
	public int? Height { get; set; }
}
