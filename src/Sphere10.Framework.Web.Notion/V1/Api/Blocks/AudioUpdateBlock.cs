using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class AudioUpdateBlock : UpdateBlock {
	[JsonProperty("audio")]
	public IFileObjectInput Audio { get; set; }
}
