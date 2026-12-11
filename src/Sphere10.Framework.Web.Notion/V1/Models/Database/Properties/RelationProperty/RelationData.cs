using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(SinglePropertyRelation), RelationType.Single)]
[JsonSubType(typeof(DualPropertyRelation), RelationType.Dual)]
[JsonFallbackSubType(typeof(SinglePropertyRelation))]
public abstract class RelationData {
	[JsonProperty("database_id")]
	public string DatabaseId { get; set; }

	[JsonProperty("type")]
	[JsonConverter(typeof(StringEnumConverter))]
	public virtual RelationType Type { get; set; }
}
