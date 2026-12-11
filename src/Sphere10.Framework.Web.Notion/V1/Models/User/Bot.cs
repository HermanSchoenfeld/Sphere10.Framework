using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class Bot {
	[JsonProperty("owner")]
	public IBotOwner Owner { get; set; }
}
