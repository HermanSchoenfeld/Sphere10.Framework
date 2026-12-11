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
