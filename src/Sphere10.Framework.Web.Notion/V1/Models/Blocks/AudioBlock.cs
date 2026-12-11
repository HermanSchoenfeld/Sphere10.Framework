using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class AudioBlock : Block, IColumnChildrenBlock, INonColumnBlock {
	[JsonProperty("audio")]
	public FileObject Audio { get; set; }

	public override BlockType Type => BlockType.Audio;
}
