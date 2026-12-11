using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DatePropertyItem : SimplePropertyItem {
	public override string Type => "date";

	[JsonProperty("date")]
	public Date Date { get; set; }
}
