using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UpdateCommentRequest {
	public string CommentId { get; set; }

	[JsonProperty("rich_text")]
	public IEnumerable<RichTextBase> RichText { get; set; }
}
