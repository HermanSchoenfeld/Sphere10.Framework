// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RollupProperty : Property {
	public override PropertyType Type => PropertyType.Rollup;

	[JsonProperty("rollup")]
	public Rollup Rollup { get; set; }
}

public class Rollup {
	[JsonProperty("relation_property_name")]
	public string RelationPropertyName { get; set; }

	[JsonProperty("relation_property_id")]
	public string RelationPropertyId { get; set; }

	[JsonProperty("rollup_property_name")]
	public string RollupPropertyName { get; set; }

	[JsonProperty("rollup_property_id")]
	public string RollupPropertyId { get; set; }

	[JsonProperty("function")]
	public string Function { get; set; }
}
