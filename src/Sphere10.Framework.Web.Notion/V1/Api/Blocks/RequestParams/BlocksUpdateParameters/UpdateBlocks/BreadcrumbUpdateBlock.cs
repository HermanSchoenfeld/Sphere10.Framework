using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class BreadcrumbUpdateBlock : IUpdateBlock {
	public BreadcrumbUpdateBlock() => Breadcrumb = new Info();

	[JsonProperty("breadcrumb")]
	public Info Breadcrumb { get; set; }

	public bool InTrash { get; set; }

	public class Info {
	}
}
