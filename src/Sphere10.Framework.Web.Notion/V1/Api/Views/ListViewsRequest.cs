// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Chooses a page of the views of a database or of a data source. A value that is null or empty is left out of the request.</summary>
public class ListViewsRequest {

	/// <summary>The ID of the database whose views are listed, or null when listing by data source.</summary>
	public string DatabaseId { get; set; }

	/// <summary>The ID of the data source whose views are listed, or null when listing by database.</summary>
	public string DataSourceId { get; set; }

	/// <summary>The cursor a previous page returned, to continue after that page, or null for the first page.</summary>
	public string StartCursor { get; set; }

	/// <summary>How many views the page holds at most, or null for Notion's default.</summary>
	public int? PageSize { get; set; }
}
