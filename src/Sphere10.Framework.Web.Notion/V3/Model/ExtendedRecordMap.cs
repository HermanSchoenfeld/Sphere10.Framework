// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// A <see cref="RecordMap"/> with everything a page needs gathered into it: the rows each collection view shows and the signed
/// addresses of its files. Notion has no such record, <see cref="NotionClient.GetPageAsync"/> assembles it.
/// </summary>
public class ExtendedRecordMap : RecordMap {

	/// <summary>The result of each collection view's query, by collection ID and then by view ID.</summary>
	[JsonProperty("collection_query")]
	public Dictionary<string, Dictionary<string, CollectionQueryResult>> CollectionQueries { get; set; } = new();

	/// <summary>
	/// The signed address of each file, keyed by the file's stored address. The main file of a block, such as an image's source or a
	/// page's cover, is also keyed by the block's ID.
	/// </summary>
	[JsonProperty("signed_urls")]
	public Dictionary<string, string> SignedUrls { get; set; } = new();
}
