using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class LinkPreviewBlock : Block, IColumnChildrenBlock, INonColumnBlock {
	[JsonProperty("link_preview")]
	public Data LinkPreview { get; set; }

	public override BlockType Type => BlockType.LinkPreview;

	public class Data {
		[JsonProperty("url")]
		public string Url { get; set; }
	}
}
