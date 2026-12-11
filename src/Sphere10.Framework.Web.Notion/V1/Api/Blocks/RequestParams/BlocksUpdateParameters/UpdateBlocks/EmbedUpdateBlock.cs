using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class EmbedUpdateBlock : UpdateBlock {
	[JsonProperty("embed")]
	public Info Embed { get; set; }

	public class Info {
		[JsonProperty("url")]
		public string Url { get; set; }
	}
}
