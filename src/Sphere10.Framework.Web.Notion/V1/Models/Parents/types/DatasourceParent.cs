// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DatasourceParent : IParentOfDatasource, IParentOfBlock, IParentOfPage {
	public string Type { get; set; } = ParentTypes.Datasource;

	[JsonProperty(ParentTypes.Datasource)]
	public string DataSourceId { get; set; }

	[JsonProperty(ParentTypes.Database)]
	public string DatabaseId { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
