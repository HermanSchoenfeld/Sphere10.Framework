// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>A line drawn across a chart at a fixed value.</summary>
public class ViewChartReferenceLine {

	/// <summary>The ID of the line.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The value the line marks.</summary>
	[JsonProperty("value")]
	public double Value { get; set; }

	/// <summary>The text at the line.</summary>
	[JsonProperty("label")]
	public string Label { get; set; }

	/// <summary>The colour of the line, one of Notion's colour names.</summary>
	[JsonProperty("color")]
	public string Color { get; set; }

	/// <summary>How the line is drawn: <c>solid</c> or <c>dash</c>.</summary>
	[JsonProperty("dash_style")]
	public string DashStyle { get; set; }
}
