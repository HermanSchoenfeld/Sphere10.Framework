// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(SinglePropertyRelationInfo), "single_property")]
[JsonSubType(typeof(DualPropertyRelationInfo), "dual_property")]
[JsonFallbackSubType(typeof(SinglePropertyRelationInfo))]
public abstract class RelationInfo {
	[JsonProperty("database_id")]
	public string DatabaseId { get; set; }

	[JsonProperty("data_source_id")]
	public string DataSourceId { get; set; }

	// No StringEnumConverter here: Type is a string, and the converter casts its value to
	// System.Enum when writing, which throws InvalidCastException on serialization. Any
	// database carrying a relation property would otherwise be unserializable.
	[JsonProperty("type")]
	public virtual string Type { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
