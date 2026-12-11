using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class TitlePropertyItem : SimplePropertyItem {
	public override string Type => "title";

	[JsonProperty("title")]
	public RichTextBase Title { get; set; }
}
