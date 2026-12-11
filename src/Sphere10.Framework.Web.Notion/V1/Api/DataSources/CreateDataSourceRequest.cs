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

/// <summary>Describes a data source to add to a database. The whole request is sent as the body.</summary>
public class CreateDataSourceRequest {

	/// <summary>The database that receives the data source.</summary>
	[JsonProperty("parent")]
	public IParentOfDataSourceRequest Parent { get; set; }

	/// <summary>The property schema of the data source, as the configuration of each property by its name.</summary>
	[JsonProperty("properties")]
	public IDictionary<string, DataSourcePropertyConfigRequest> Properties { get; set; }

	/// <summary>The title of the data source as rich text, or null for none.</summary>
	[JsonProperty("title")]
	public IEnumerable<RichTextBaseInput> Title { get; set; }

	/// <summary>The icon of the data source, or null for none.</summary>
	[JsonProperty("icon")]
	public IPageIconRequest Icon { get; set; }
}
