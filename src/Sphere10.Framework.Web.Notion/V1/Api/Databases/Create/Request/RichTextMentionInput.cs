using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RichTextMentionInput : RichTextBaseInput {
	public override RichTextType Type => RichTextType.Mention;

	[JsonProperty("mention")]
	public MentionInput Mention { get; set; }
}
