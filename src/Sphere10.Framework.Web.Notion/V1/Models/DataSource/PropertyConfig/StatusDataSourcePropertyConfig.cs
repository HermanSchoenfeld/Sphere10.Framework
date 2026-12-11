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

public class StatusDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Status;

	[JsonProperty("status")]
	public StatusConfig Status { get; set; }
}

public class StatusConfig {
	[JsonProperty("options")]
	public IEnumerable<StatusOption> Options { get; set; }

	[JsonProperty("groups")]
	public IEnumerable<StatusGroup> Groups { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}

public class StatusOption {
	[JsonProperty("id")]
	public string Id { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; }

	[JsonProperty("color")]
	public Color? Color { get; set; }
}

public class StatusGroup {
	[JsonProperty("id")]
	public string Id { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; }

	[JsonProperty("color")]
	public Color? Color { get; set; }

	[JsonProperty("option_ids")]
	public IEnumerable<string> OptionIds { get; set; }
}
