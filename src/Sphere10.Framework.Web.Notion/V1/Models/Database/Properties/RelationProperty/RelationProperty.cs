using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RelationProperty : Property {
	public override PropertyType Type => PropertyType.Relation;

	[JsonProperty("relation")]
	public RelationData Relation { get; set; }
}
