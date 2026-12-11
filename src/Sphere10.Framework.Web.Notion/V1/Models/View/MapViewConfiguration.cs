// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The configuration of a map view.</summary>
public class MapViewConfiguration : ViewConfiguration {

	/// <inheritdoc />
	public override string Type => ViewType.MapValue;

	/// <summary>The height of the map: <c>small</c>, <c>medium</c>, <c>large</c> or <c>extra_large</c>.</summary>
	[JsonProperty("height")]
	public string Height { get; set; }

	/// <summary>The ID of the place property that puts a page on the map.</summary>
	[JsonProperty("map_by")]
	public string MapBy { get; set; }

	/// <summary>The name of that property, which Notion adds when it returns a view.</summary>
	[JsonProperty("map_by_property_name")]
	public string MapByPropertyName { get; set; }

	/// <summary>The properties shown for each place, in order. Null when the view has none of its own.</summary>
	[JsonProperty("properties")]
	public ViewPropertyConfiguration[] Properties { get; set; }
}
