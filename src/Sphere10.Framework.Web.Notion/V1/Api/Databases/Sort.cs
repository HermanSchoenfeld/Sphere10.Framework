// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>One sort of a data source query, which orders the results by a property or by a timestamp of the pages.</summary>
public class Sort {

	/// <summary>The name of the property to sort by, or null when sorting by a timestamp.</summary>
	[JsonProperty("property")]
	public string Property { get; set; }

	/// <summary>The timestamp of the pages to sort by, when not sorting by a property.</summary>
	[JsonProperty("timestamp")]
	[JsonConverter(typeof(StringEnumConverter))]
	public Timestamp Timestamp { get; set; }

	/// <summary>Whether the results ascend or descend.</summary>
	[JsonProperty("direction")]
	[JsonConverter(typeof(StringEnumConverter))]
	public Direction Direction { get; set; }
}
