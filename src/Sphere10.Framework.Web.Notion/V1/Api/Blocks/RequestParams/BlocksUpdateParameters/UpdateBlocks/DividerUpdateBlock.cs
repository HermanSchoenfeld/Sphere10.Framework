using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DividerUpdateBlock : IUpdateBlock {
	public DividerUpdateBlock() => Divider = new Info();

	[JsonProperty("divider")]
	public Info Divider { get; set; }

	public bool InTrash { get; set; }

	public class Info {
	}
}
