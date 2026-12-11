using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FileBlock : Block, IColumnChildrenBlock, INonColumnBlock {
	[JsonProperty("file")]
	public FileObject File { get; set; }

	public override BlockType Type => BlockType.File;
}
