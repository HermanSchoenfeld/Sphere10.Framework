// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Chooses the property of a page that <see cref="IPagesClient.RetrievePagePropertyItemAsync"/> fetches, and a page of its values
/// when the property holds a list of them.
/// </summary>
public class RetrievePropertyItemParameters : IPaginationParameters {

	/// <summary>The ID of the page.</summary>
	public string PageId { get; set; }

	/// <summary>The ID of the property, as the page gives it for each of its properties.</summary>
	public string PropertyId { get; set; }

	/// <summary>The cursor a previous page of values returned, to continue after that page, or null for the first page.</summary>
	public string StartCursor { get; set; }

	/// <summary>How many values the page holds at most, or null for Notion's default.</summary>
	public int? PageSize { get; set; }
}
