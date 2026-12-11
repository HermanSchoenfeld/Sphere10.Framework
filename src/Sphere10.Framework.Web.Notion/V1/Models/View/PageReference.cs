using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PageReference {
	[JsonProperty("object")]
	public string Object { get; set; }

	[JsonProperty("id")]
	public string Id { get; set; }
}
