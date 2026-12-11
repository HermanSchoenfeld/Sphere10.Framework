// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>One column as a view or a page presents it: whether it shows and, in a table, how wide.</summary>
public class CollectionViewProperty {

	/// <summary>The ID of the column.</summary>
	[JsonProperty("property")]
	public string Property { get; set; }

	/// <summary>Whether the column is shown.</summary>
	[JsonProperty("visible")]
	public bool Visible { get; set; }

	/// <summary>The width of the column in a table view, in pixels.</summary>
	[JsonProperty("width")]
	public double? Width { get; set; }

	/// <summary>Whether a table view wraps the text of the column.</summary>
	[JsonProperty("wrap")]
	public bool? Wrap { get; set; }
}
