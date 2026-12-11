using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class AudioBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("audio")]
	public FileObject Audio { get; set; }

	public override BlockType Type => BlockType.Audio;
}
