// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names the view to query and sizes the first page of results. The request is sent as the body without the view's ID.</summary>
public class CreateViewQueryRequest {

	/// <summary>The ID of the view to query. It travels in the address, not in the body.</summary>
	[JsonIgnore]
	public string ViewId { get; set; }

	/// <summary>How many results the first page holds at most, or null for Notion's default.</summary>
	[JsonProperty("page_size")]
	public int? PageSize { get; set; }
}
