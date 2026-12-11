using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class EmailPropertyItem : SimplePropertyItem {
	public override string Type => "email";

	[JsonProperty("email")]
	public string Email { get; set; }
}
