// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DualPropertyRelation : RelationData {
	public override RelationType Type => RelationType.Dual;

	[JsonProperty("dual_property")]
	public Data DualProperty { get; set; }

	public class Data {
		[JsonProperty("synced_property_name")]
		public string SyncedPropertyName { get; set; }

		[JsonProperty("synced_property_id")]
		public string SyncedPropertyId { get; set; }
	}
}
