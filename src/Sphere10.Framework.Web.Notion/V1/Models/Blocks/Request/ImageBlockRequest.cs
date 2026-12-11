using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ImageBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("image")]
	public FileObject Image { get; set; }

	public override BlockType Type => BlockType.Image;
}
