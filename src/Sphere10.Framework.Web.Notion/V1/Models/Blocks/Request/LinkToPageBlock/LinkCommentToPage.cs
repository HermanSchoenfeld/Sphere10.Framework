using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class LinkCommentToPage : ILinkToPage {
	[JsonProperty("type")]
	public string Type => "comment_id";

	[JsonProperty("comment_id")]
	public string CommentId { get; set; }
}
