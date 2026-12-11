// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>One sort of a view, by a property or by a timestamp of the page.</summary>
public class ViewSort {

	/// <summary>The name or ID of the property sorted by, or null for a sort by <see cref="Timestamp"/>.</summary>
	[JsonProperty("property")]
	public string Property { get; set; }

	/// <summary>The timestamp sorted by, <c>created_time</c> or <c>last_edited_time</c>, or null for a sort by <see cref="Property"/>.</summary>
	[JsonProperty("timestamp")]
	public string Timestamp { get; set; }

	/// <summary>The direction: <c>ascending</c> or <c>descending</c>.</summary>
	[JsonProperty("direction")]
	public string Direction { get; set; }
}
