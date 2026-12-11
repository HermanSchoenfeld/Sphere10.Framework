using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ParentPageInput {
	[JsonProperty("page_id")]
	public string PageId { get; set; }
}
