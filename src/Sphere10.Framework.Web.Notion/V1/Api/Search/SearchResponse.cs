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

/// <summary>A page of the pages and data sources that a search found.</summary>
public class SearchResponse : PaginatedList<ISearchResponseObject> {

	/// <summary>The member Notion adds to a list of search results, which holds nothing.</summary>
	[JsonProperty("page_or_database")]
	public Dictionary<string, object> PageOrDatabase { get; set; }

	/// <summary>The members of the reply that this class has no property for, kept under their names.</summary>
	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
