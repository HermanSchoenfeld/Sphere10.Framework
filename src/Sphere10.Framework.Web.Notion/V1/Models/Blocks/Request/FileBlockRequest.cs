using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FileBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("file")]
	public FileObject File { get; set; }

	public override BlockType Type => BlockType.File;
}
