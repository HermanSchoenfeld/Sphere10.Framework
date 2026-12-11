// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>How <see cref="NotionClient.QueryCollectionAsync"/> queries a view of a database.</summary>
public class QueryCollectionOptions {

	/// <summary>The most rows to return for the view, or for each of its groups.</summary>
	public int Limit { get; set; } = 999;

	/// <summary>Text the rows must contain, or the empty string for every row.</summary>
	public string SearchQuery { get; set; } = string.Empty;

	/// <summary>The IANA time zone date filters are evaluated in, or null for the client's own.</summary>
	public string UserTimeZone { get; set; }

	/// <summary>Whether to include the blocks a card needs to show its cover.</summary>
	public bool LoadContentCover { get; set; } = true;

	/// <summary>The workspace of the collection, which Notion needs for a collection the caller reaches through a shared page.</summary>
	public string SpaceId { get; set; }
}
