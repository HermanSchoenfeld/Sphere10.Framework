// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>A view placed in a row of a dashboard view.</summary>
public class ViewDashboardWidget {

	/// <summary>The ID of the widget.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The ID of the view the widget shows.</summary>
	[JsonProperty("view_id")]
	public string ViewId { get; set; }

	/// <summary>How many of the row's twelve columns the widget takes.</summary>
	[JsonProperty("width")]
	public int? Width { get; set; }

	/// <summary>The index of the widget's row, from zero.</summary>
	[JsonProperty("row_index")]
	public int? RowIndex { get; set; }
}
