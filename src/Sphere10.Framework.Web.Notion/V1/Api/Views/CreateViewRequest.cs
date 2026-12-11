// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Describes a view to create. The whole request is sent as the body, and a member that is null is left out.</summary>
public class CreateViewRequest {

	/// <summary>The ID of the data source the view shows.</summary>
	[JsonProperty("data_source_id")]
	public string DataSourceId { get; set; }

	/// <summary>The name of the view.</summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>The layout of the view, such as a table, board or calendar.</summary>
	[JsonProperty("type")]
	public ViewType Type { get; set; }

	/// <summary>The ID of the database the view is created in, or null to name none.</summary>
	[JsonProperty("database_id")]
	public string DatabaseId { get; set; }

	/// <summary>The filter of the view, as an object that is written to JSON as it is, or null for none.</summary>
	[JsonProperty("filter")]
	public object Filter { get; set; }

	/// <summary>The sorts of the view, the first one deciding first, or null for none.</summary>
	[JsonProperty("sorts")]
	public IEnumerable<ViewSort> Sorts { get; set; }

	/// <summary>The settings of the view's layout, or null for Notion's defaults.</summary>
	[JsonProperty("configuration")]
	public ViewConfiguration Configuration { get; set; }
}
