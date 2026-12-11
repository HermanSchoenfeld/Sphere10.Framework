// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>A page template of a data source, from which new pages of the data source can be made.</summary>
public class DataSourceTemplate {

	/// <summary>The ID of the template.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The name of the template.</summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>Whether this is the default template of the data source.</summary>
	[JsonProperty("is_default")]
	public bool IsDefault { get; set; }
}
