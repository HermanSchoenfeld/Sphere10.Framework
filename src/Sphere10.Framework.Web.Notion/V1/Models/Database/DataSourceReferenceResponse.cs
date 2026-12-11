using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DataSourceReferenceResponse {
	[JsonProperty("id")]
	public string DataSourceId { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; }
}
