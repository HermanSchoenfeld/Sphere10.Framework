using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RichTextEquationInput : RichTextBaseInput {
	public override RichTextType Type => RichTextType.Equation;

	[JsonProperty("equation")]
	public Equation Equation { get; set; }
}
