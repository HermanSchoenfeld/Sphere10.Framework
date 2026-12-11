using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UserOwner : IBotOwner {
	[JsonProperty("user")]
	public User User { get; set; }

	public string Type { get; set; }
}
