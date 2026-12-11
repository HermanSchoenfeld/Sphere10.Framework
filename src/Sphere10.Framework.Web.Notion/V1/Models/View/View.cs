// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// A view of a database: one way of showing a data source, as a table, board, calendar or another layout, with its own filter, sorts
/// and configuration.
/// </summary>
public class View : IObject {

	/// <summary>The ID of the view.</summary>
	public string Id { get; set; }

	/// <summary>The kind of object, which is a view.</summary>
	public ObjectType Object => ObjectType.View;

	/// <summary>The layout of the view, which also says which class <see cref="Configuration"/> has.</summary>
	[JsonProperty("type")]
	public ViewType Type { get; set; }

	/// <summary>The name of the view, as its tab shows it.</summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>The ID of the data source the view shows. A dashboard view has none.</summary>
	[JsonProperty("data_source_id")]
	public string DataSourceId { get; set; }

	/// <summary>The database the view belongs to.</summary>
	[JsonProperty("parent")]
	public DatabaseParent Parent { get; set; }

	/// <summary>When the view was created.</summary>
	[JsonProperty("created_time")]
	public DateTime CreatedTime { get; set; }

	/// <summary>When the view was last changed.</summary>
	[JsonProperty("last_edited_time")]
	public DateTime LastEditedTime { get; set; }

	/// <summary>The address of the view in Notion.</summary>
	[JsonProperty("url")]
	public string Url { get; set; }

	/// <summary>The user who created the view.</summary>
	[JsonProperty("created_by")]
	public PartialUser CreatedBy { get; set; }

	/// <summary>The user who last changed the view.</summary>
	[JsonProperty("last_edited_by")]
	public PartialUser LastEditedBy { get; set; }

	/// <summary>
	/// The filter that selects the pages of the view, in the shape of the filter of a data source query, or null for every page. It
	/// is kept as Notion sent it.
	/// </summary>
	[JsonProperty("filter")]
	public JToken Filter { get; set; }

	/// <summary>The sorts that order the pages of the view, the first deciding first. Null leaves the pages in the order they were arranged by hand.</summary>
	[JsonProperty("sorts")]
	public IEnumerable<ViewSort> Sorts { get; set; }

	/// <summary>
	/// The quick filters shown above the view: for each property, by name or ID, a filter condition without its <c>property</c>
	/// member. Null or empty when the view has none.
	/// </summary>
	[JsonProperty("quick_filters")]
	public IDictionary<string, JToken> QuickFilters { get; set; }

	/// <summary>How the layout presents the pages, or null when the view keeps the defaults.</summary>
	[JsonProperty("configuration")]
	public ViewConfiguration Configuration { get; set; }

	/// <summary>The ID of the dashboard view that holds this view as a widget, or null for a view with a tab of its own.</summary>
	[JsonProperty("dashboard_view_id")]
	public string DashboardViewId { get; set; }
}
