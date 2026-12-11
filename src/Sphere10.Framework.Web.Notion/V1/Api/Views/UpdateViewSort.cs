// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>One sort of a view as it is sent when the view is changed, which orders the view by a property.</summary>
public class UpdateViewSort {

	/// <summary>The name or ID of the property to sort by.</summary>
	[JsonProperty("property")]
	public string Property { get; set; }

	/// <summary>The direction of the sort, <c>ascending</c> or <c>descending</c>.</summary>
	[JsonProperty("direction")]
	public string Direction { get; set; }
}
