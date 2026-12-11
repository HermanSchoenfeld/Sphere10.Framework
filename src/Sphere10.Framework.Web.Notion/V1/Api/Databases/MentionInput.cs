using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class MentionInput {
	[JsonProperty("type")]
	public string Type { get; set; }

	[JsonProperty("user")]
	public Person User { get; set; }

	[JsonProperty("page")]
	public ObjectId Page { get; set; }

	[JsonProperty("database")]
	public ObjectId Database { get; set; }

	[JsonProperty("date")]
	public Date Date { get; set; }
}
