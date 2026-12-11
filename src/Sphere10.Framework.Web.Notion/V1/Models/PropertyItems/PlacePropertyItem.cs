using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PlacePropertyItem : SimplePropertyItem {
	public override string Type => "place";

	[JsonProperty("place")]
	public PlacePropertyValue.PlaceInfo Place { get; set; }
}
