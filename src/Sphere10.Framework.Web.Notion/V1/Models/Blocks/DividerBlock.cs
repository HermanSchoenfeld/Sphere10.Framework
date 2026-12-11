using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DividerBlock : Block, IColumnChildrenBlock, INonColumnBlock {
	[JsonProperty("divider")]
	public Data Divider { get; set; }

	public override BlockType Type => BlockType.Divider;

	public class Data {
	}
}
