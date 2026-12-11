using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RelationPropertyItem : SimplePropertyItem {
	public override string Type => "relation";

	[JsonProperty("relation")]
	public ObjectId Relation { get; set; }
}
