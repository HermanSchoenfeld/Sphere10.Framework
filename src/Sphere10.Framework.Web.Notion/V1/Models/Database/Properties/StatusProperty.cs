using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class StatusProperty : Property {
	public override PropertyType Type => PropertyType.Status;

	[JsonProperty("status")]
	public StatusConfig Status { get; set; }
}
