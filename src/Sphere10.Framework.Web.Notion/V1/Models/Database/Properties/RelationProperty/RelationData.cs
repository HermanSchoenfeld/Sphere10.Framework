// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(SinglePropertyRelation), RelationType.Single)]
[JsonSubType(typeof(DualPropertyRelation), RelationType.Dual)]
[JsonFallbackSubType(typeof(SinglePropertyRelation))]
public abstract class RelationData {
	[JsonProperty("database_id")]
	public string DatabaseId { get; set; }

	[JsonProperty("type")]
	[JsonConverter(typeof(StringEnumConverter))]
	public virtual RelationType Type { get; set; }
}
