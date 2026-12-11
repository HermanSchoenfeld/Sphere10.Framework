// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The presentation of one column of a simple table.</summary>
public class TableColumnFormat {

	/// <summary>The width of the column in pixels, or null for the default.</summary>
	[JsonProperty("width")]
	public double? Width { get; set; }

	/// <summary>The colour of the column, or null for none.</summary>
	[JsonProperty("color")]
	public string Color { get; set; }
}
