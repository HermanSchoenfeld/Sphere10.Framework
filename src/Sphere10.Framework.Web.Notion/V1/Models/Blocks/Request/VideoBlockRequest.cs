using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class VideoBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("video")]
	public FileObject Video { get; set; }

	public override BlockType Type => BlockType.Video;
}
