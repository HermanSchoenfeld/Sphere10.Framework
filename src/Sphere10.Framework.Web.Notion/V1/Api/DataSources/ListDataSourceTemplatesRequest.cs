// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Chooses a page of the page templates of a data source.</summary>
public class ListDataSourceTemplatesRequest : IPaginationParameters {

	/// <summary>The ID of the data source.</summary>
	public string DataSourceId { get; set; }

	/// <summary>Text that the name of a template must contain, compared without regard to case, or null for every template.</summary>
	public string Name { get; set; }

	/// <summary>The cursor a previous page returned, to continue after that page, or null for the first page.</summary>
	public string StartCursor { get; set; }

	/// <summary>How many templates the page holds at most, or null for Notion's default.</summary>
	public int? PageSize { get; set; }
}
