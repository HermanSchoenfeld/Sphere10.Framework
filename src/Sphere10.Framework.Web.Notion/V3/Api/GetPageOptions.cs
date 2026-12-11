// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>What <see cref="NotionClient.GetPageAsync"/> gathers besides the page's own blocks.</summary>
public class GetPageOptions {

	/// <summary>How many collection queries run at a time.</summary>
	public int Concurrency { get; set; } = 3;

	/// <summary>Whether to fetch the blocks the page refers to that its first part did not include.</summary>
	public bool FetchMissingBlocks { get; set; } = true;

	/// <summary>Whether to query every view of every database on the page for its rows.</summary>
	public bool FetchCollections { get; set; } = true;

	/// <summary>Whether to ask Notion for signed addresses of the page's files.</summary>
	public bool SignFileUrls { get; set; } = true;

	/// <summary>How many blocks the first part of the page holds at most.</summary>
	public int ChunkLimit { get; set; } = 100;

	/// <summary>The part of the page to start from.</summary>
	public int ChunkNumber { get; set; }

	/// <summary>Whether a collection that cannot be queried fails the call. A public page may show a private database, which Notion refuses.</summary>
	public bool ThrowOnCollectionErrors { get; set; }

	/// <summary>The most rows to fetch per view, or per group of a grouped view.</summary>
	public int CollectionReducerLimit { get; set; } = 999;

	/// <summary>Whether to fetch the pages that relation columns of the page's rows point to.</summary>
	public bool FetchRelationPages { get; set; }
}
