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

public class RollupPropertyItem : SimplePropertyItem {
	public override string Type => "rollup";

	[JsonProperty("rollup")]
	public Data Rollup { get; set; }

	public class Data {
		[JsonProperty("type")]
		public string Type { get; set; }

		[JsonProperty("function")]
		public string Function { get; set; }

		[JsonProperty("number")]
		public double? Number { get; set; }

		[JsonProperty("date")]
		public Date Date { get; set; }

		[JsonProperty("array")]
		public IEnumerable<Dictionary<string, object>> Array { get; set; }

		[JsonProperty("unsupported")]
		public Dictionary<string, object> Unsupported { get; set; }

		[JsonProperty("incomplete")]
		public Dictionary<string, object> Incomplete { get; set; }
	}
}
