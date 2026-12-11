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

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(DatabaseParent), "database_id")]
[JsonSubType(typeof(DatasourceParent), "data_source_id")]
[JsonFallbackSubType(typeof(DatabaseParent))]
public interface IParentOfDatasource {
	[JsonProperty("type")]
	string Type { get; set; }
}
