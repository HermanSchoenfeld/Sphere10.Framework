using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class TabBlock : Block, IColumnChildrenBlock, INonColumnBlock {
	public override BlockType Type => BlockType.Tab;

	[JsonProperty("tab")]
	public Data Tab { get; set; }

	public class Data {
	}
}
