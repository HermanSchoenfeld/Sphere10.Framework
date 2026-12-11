using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RelationDataSourcePropertyConfigRequest : DataSourcePropertyConfigRequest {
	[JsonProperty("type")]
	public override string Type => "relation";

	[JsonProperty("relation")]
	public IRelationInfoRequest Relation { get; set; }
}
