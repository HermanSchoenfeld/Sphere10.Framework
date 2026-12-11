using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PageParentOfDatabaseRequest : IParentOfDatabaseRequest {
	[JsonProperty("type")]
	public string Type => "page_id";

	[JsonProperty("page_id")]
	public string PageId { get; set; }
}
