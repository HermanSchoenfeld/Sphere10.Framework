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

/// <summary>A page of the results of a data source query. Each result is a page or, in a wiki, a data source.</summary>
public class QueryDataSourceResponse : PaginatedList<IQueryDataSourceResponseObject> {

	/// <summary>The member Notion adds to a list of pages and data sources, which holds nothing.</summary>
	[JsonProperty("page_or_data_source")]
	public Dictionary<string, object> PageOrDataSource { get; set; }

	/// <summary>The members of the reply that this model does not know, by name.</summary>
	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
