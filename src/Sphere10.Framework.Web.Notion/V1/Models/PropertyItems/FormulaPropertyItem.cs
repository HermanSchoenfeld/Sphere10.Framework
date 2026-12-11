using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FormulaPropertyItem : SimplePropertyItem {
	public override string Type => "formula";

	[JsonProperty("formula")]
	public FormulaValue Formula { get; set; }
}
