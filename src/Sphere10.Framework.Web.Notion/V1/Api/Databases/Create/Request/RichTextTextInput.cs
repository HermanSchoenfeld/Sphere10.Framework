using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RichTextTextInput : RichTextBaseInput {
	public override RichTextType Type => RichTextType.Text;

	[JsonProperty("text")]
	public Text Text { get; set; }
}
