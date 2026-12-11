// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// One view of a database: a table, gallery, list, board, calendar or timeline with its own columns, filter, sort and grouping.
/// </summary>
public class CollectionView {

	/// <summary>The ID of the view.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The layout of the view: <c>table</c>, <c>gallery</c>, <c>list</c>, <c>board</c>, <c>calendar</c> or <c>timeline</c>.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The name of the view.</summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>How the view presents the rows.</summary>
	[JsonProperty("format")]
	public CollectionViewFormat Format { get; set; }

	/// <summary>The number of changes made to the record.</summary>
	[JsonProperty("version")]
	public long Version { get; set; }

	/// <summary>False once the view is deleted. A record that does not say is read as alive.</summary>
	[JsonProperty("alive")]
	public bool Alive { get; set; } = true;

	/// <summary>The ID of the block that holds the view.</summary>
	[JsonProperty("parent_id")]
	public string ParentId { get; set; }

	/// <summary>The table of the parent, normally <c>block</c>.</summary>
	[JsonProperty("parent_table")]
	public string ParentTable { get; set; }

	/// <summary>The workspace of the view.</summary>
	[JsonProperty("space_id")]
	public string SpaceId { get; set; }

	/// <summary>
	/// The filter, sort, aggregations and grouping of the view, as Notion stores them. <see cref="NotionClient.QueryCollectionAsync"/>
	/// sends it back unchanged to get the rows the view shows.
	/// </summary>
	[JsonProperty("query2")]
	public JObject Query2 { get; set; }

	/// <summary>The rows in the order the author dragged them into, for a view without a sort.</summary>
	[JsonProperty("page_sort")]
	public string[] PageSort { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }

	/// <summary>
	/// The groups of a grouped view in the order the author arranged them, each with whether the author hid it. A board keeps its
	/// columns here. A view that is not grouped, or whose author never arranged its groups, has none.
	/// </summary>
	public CollectionViewGroup[] GetGroups() {
		// A board stores its columns apart from the groups of any other view, and newer boards under a second name.
		var stored = Type == "board" ? Format?.BoardGroups ?? Format?.BoardColumns : Format?.CollectionGroups;
		return stored.ToEmptyIfNull().OfType<JObject>().Select(group => group.ToObject<CollectionViewGroup>()).ToArray();
	}
}
