using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class NumberPropertyItem : SimplePropertyItem {
	public override string Type => "number";

	[JsonProperty("number")]
	public double? Number { get; set; }
}
