using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FileUpdateBlock : UpdateBlock {
	[JsonProperty("file")]
	public IFileObjectInput File { get; set; }
}
