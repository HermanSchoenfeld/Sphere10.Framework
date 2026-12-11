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

/// <summary>The first data source of a database that is being created.</summary>
public class InitialDataSourceRequest {

	/// <summary>The property schema of the data source, as the configuration of each property by its name.</summary>
	[JsonProperty("properties")]
	public Dictionary<string, DataSourcePropertyConfigRequest> Properties { get; set; }
}
