using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ImageUpdateBlock : UpdateBlock {
	[JsonProperty("image")]
	public IFileObjectInput Image { get; set; }
}
