// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// The new parent of a page that <see cref="IPagesClient.MoveAsync"/> moves: a page, or the data source of a database. Create it
/// with <see cref="Page"/> or <see cref="DataSource"/>.
/// </summary>
public class MovePageParent {

	/// <summary>The kind of parent: <c>page_id</c> when <see cref="PageId"/> names it and <c>data_source_id</c> when <see cref="DataSourceId"/> does.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The ID of the page, when the parent is a page.</summary>
	[JsonProperty("page_id")]
	public string PageId { get; set; }

	/// <summary>
	/// The ID of the data source, when the page becomes a row of a database. <see cref="IDatabasesClient.RetrieveAsync"/> lists the data
	/// sources of a database.
	/// </summary>
	[JsonProperty("data_source_id")]
	public string DataSourceId { get; set; }

	/// <summary>A parent that is a page.</summary>
	/// <param name="pageId">The ID of the page.</param>
	public static MovePageParent Page(string pageId)
		=> new() { Type = "page_id", PageId = pageId };

	/// <summary>A parent that is the data source of a database.</summary>
	/// <param name="dataSourceId">The ID of the data source.</param>
	public static MovePageParent DataSource(string dataSourceId)
		=> new() { Type = "data_source_id", DataSourceId = dataSourceId };
}
