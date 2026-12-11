// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names a page as the parent of a database.</summary>
public class PageParentOfDatabaseRequest : IParentOfDatabaseRequest {

	/// <summary>The kind of parent, always <c>page_id</c>.</summary>
	[JsonProperty("type")]
	public string Type => "page_id";

	/// <summary>The ID of the page.</summary>
	[JsonProperty("page_id")]
	public string PageId { get; set; }
}
