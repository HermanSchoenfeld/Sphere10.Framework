using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UrlPropertyItem : SimplePropertyItem {
	public override string Type => "url";

	[JsonProperty("url")]
	public string Url { get; set; }
}
