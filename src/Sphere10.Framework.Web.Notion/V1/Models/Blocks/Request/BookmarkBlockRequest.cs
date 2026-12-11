using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class BookmarkBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("bookmark")]
	public Info Bookmark { get; set; }

	public override BlockType Type => BlockType.Bookmark;

	public class Info {
		[JsonProperty("url")]
		public string Url { get; set; }

		[JsonProperty("caption")]
		public IEnumerable<RichTextBase> Caption { get; set; }
	}
}
