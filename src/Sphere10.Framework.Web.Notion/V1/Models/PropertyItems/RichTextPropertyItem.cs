using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RichTextPropertyItem : SimplePropertyItem {
	public override string Type => "rich_text";

	[JsonProperty("rich_text")]
	public RichTextBase RichText { get; set; }
}
