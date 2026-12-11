using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(DatabaseParent), "database_id")]
[JsonSubType(typeof(DatasourceParent), "data_source_id")]
[JsonFallbackSubType(typeof(DatabaseParent))]
public interface IParentOfDatasource {
	[JsonProperty("type")]
	string Type { get; set; }
}
