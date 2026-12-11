using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class VideoUpdateBlock : UpdateBlock {
	[JsonProperty("video")]
	public IFileObjectInput Video { get; set; }
}
