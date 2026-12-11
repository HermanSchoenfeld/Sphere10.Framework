using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class VideoBlock : Block, IColumnChildrenBlock, INonColumnBlock {
	[JsonProperty("video")]
	public FileObject Video { get; set; }

	public override BlockType Type => BlockType.Video;
}
