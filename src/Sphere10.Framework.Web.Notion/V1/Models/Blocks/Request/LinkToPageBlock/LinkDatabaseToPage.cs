using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class LinkDatabaseToPage : ILinkToPage {
	[JsonProperty("type")]
	public string Type => "database_id";

	[JsonProperty("database_id")]
	public string DatabaseId { get; set; }
}
