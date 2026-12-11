// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names a parent block and chooses a page of its children.</summary>
public class BlockRetrieveChildrenRequest : IPaginationParameters {

	/// <summary>The cursor a previous page returned, to continue after that page, or null for the first page.</summary>
	public string StartCursor { get; set; }

	/// <summary>How many children the page holds at most, or null for Notion's default.</summary>
	public int? PageSize { get; set; }

	/// <summary>The ID of the parent block, which goes into the address.</summary>
	public string BlockId { get; set; }
}
