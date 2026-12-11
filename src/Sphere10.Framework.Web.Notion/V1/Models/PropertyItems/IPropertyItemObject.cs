// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "object")]
[JsonSubType(typeof(SimplePropertyItem), "property_item")]
[JsonSubType(typeof(ListPropertyItem), "list")]
[JsonFallbackSubType(typeof(SimplePropertyItem))]
public interface IPropertyItemObject {
	[JsonProperty("object")]
	string Object { get; }

	[JsonProperty("type")]
	string Type { get; }

	[JsonProperty("id")]
	string Id { get; }

	/// <summary>
	///     Only present in paginated property values with another page of results. If present, the url the user can request to
	///     get the next page of results.
	/// </summary>
	[JsonProperty("next_url")]
	string NextURL { get; }
}
