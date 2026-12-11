using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

internal class DateJsonObject {
	[JsonProperty("start")]
	public string Start { get; set; }

	[JsonProperty("end")]
	public string End { get; set; }

	[JsonProperty("time_zone")]
	public string TimeZone { get; set; }
}
