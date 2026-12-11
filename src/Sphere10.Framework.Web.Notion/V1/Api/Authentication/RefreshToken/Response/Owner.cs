using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class Owner {
	[JsonProperty("workspace")]
	public bool Workspace { get; set; }
}
