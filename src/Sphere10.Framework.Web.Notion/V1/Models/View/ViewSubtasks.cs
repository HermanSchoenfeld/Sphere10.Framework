// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>How a table nests sub-items under their parents.</summary>
public class ViewSubtasks {

	/// <summary>The ID of the relation property that links a sub-item to its parent.</summary>
	[JsonProperty("property_id")]
	public string PropertyId { get; set; }

	/// <summary>How sub-items are shown: <c>show</c>, <c>hidden</c>, <c>flattened</c> or <c>disabled</c>.</summary>
	[JsonProperty("display_mode")]
	public string DisplayMode { get; set; }

	/// <summary>What the view's filter applies to: <c>parents</c>, <c>parents_and_subitems</c> or <c>subitems</c>.</summary>
	[JsonProperty("filter_scope")]
	public string FilterScope { get; set; }

	/// <summary>The ID of the column that holds the toggle which opens a parent.</summary>
	[JsonProperty("toggle_column_id")]
	public string ToggleColumnId { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
