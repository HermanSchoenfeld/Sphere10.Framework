using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RelationDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Relation;

	[JsonProperty("relation")]
	public RelationInfo Relation { get; set; }
}
