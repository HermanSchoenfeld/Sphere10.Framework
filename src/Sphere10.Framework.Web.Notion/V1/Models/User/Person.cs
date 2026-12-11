using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class Person {
	[JsonProperty("email")]
	public string Email { get; set; }
}
