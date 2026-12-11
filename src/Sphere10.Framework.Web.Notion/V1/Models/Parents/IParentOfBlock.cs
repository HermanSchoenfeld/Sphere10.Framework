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
[JsonSubType(typeof(DatabaseParent), ParentTypes.Database)]
[JsonSubType(typeof(DatasourceParent), ParentTypes.Datasource)]
[JsonSubType(typeof(PageParent), ParentTypes.Page)]
[JsonSubType(typeof(BlockParent), ParentTypes.Block)]
[JsonSubType(typeof(WorkspaceParent), ParentTypes.Workspace)]
[JsonFallbackSubType(typeof(BlockParent))]
public interface IParentOfBlock {
	[JsonProperty("type")]
	string Type { get; set; }
}
