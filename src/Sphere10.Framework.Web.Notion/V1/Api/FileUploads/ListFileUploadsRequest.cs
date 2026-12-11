// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Chooses a page of the integration's file uploads, optionally only those of one status.</summary>
public class ListFileUploadsRequest {

	/// <summary>
	/// The status of the uploads to list, one of <c>pending</c>, <c>uploaded</c>, <c>expired</c> and <c>failed</c>, or null for every
	/// status.
	/// </summary>
	public string Status { get; set; }

	/// <summary>The cursor a previous page returned, to continue after that page, or null for the first page.</summary>
	public string StartCursor { get; set; }

	/// <summary>How many uploads the page holds, which is 100 at most, or null for Notion's default of 100.</summary>
	public int? PageSize { get; set; }
}
