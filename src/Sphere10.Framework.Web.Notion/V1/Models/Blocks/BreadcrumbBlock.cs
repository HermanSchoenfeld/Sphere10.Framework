using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class BreadcrumbBlock : Block, IColumnChildrenBlock, INonColumnBlock {
	[JsonProperty("breadcrumb")]
	public Data Breadcrumb { get; set; }

	public override BlockType Type => BlockType.Breadcrumb;

	public class Data {
	}
}
