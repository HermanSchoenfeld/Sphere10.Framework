using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CheckboxPropertyItem : SimplePropertyItem {
	public override string Type => "checkbox";

	[JsonProperty("checkbox")]
	public bool Checkbox { get; set; }
}
