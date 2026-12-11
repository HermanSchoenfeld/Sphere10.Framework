using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class SelectPropertyItem : SimplePropertyItem {
	public override string Type => "select";

	[JsonProperty("select")]
	public SelectOption Select { get; set; }
}
