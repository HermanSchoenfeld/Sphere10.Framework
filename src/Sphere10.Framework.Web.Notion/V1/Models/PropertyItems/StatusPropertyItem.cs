using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class StatusPropertyItem : SimplePropertyItem {
	public override string Type => "status";

	[JsonProperty("status")]
	public SelectOption Status { get; set; }
}
