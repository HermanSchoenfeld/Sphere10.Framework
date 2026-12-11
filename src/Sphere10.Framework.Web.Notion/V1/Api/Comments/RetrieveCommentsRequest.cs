// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names a page or block and chooses a page of its comments.</summary>
public class RetrieveCommentsRequest : IPaginationParameters {

	/// <summary>The ID of the page or block whose comments are listed.</summary>
	public string BlockId { get; set; }

	/// <summary>The cursor a previous page returned, to continue after that page, or null for the first page.</summary>
	public string StartCursor { get; set; }

	/// <summary>How many comments the page holds at most, or null for Notion's default.</summary>
	public int? PageSize { get; set; }
}
