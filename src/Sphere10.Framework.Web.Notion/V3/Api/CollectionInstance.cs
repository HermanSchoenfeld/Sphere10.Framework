// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The reply of a collection query: which rows the view shows, and the records of those rows.</summary>
public class CollectionInstance {

	/// <summary>The rows as blocks, with the collection, the view and the users they mention.</summary>
	[JsonProperty("recordMap")]
	public RecordMap RecordMap { get; set; }

	/// <summary>Which rows the view shows, in order and by group.</summary>
	[JsonProperty("result")]
	public CollectionQueryResult Result { get; set; }
}
