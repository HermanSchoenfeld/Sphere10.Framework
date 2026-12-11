using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class TableOfContentsUpdateBlock : IUpdateBlock {
	public TableOfContentsUpdateBlock() => TableOfContents = new Info();

	[JsonProperty("table_of_contents")]
	public Info TableOfContents { get; set; }

	public bool InTrash { get; set; }

	public class Info {
	}
}
