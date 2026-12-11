using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ParagraphUpdateBlock : UpdateBlock {
	[JsonProperty("paragraph")]
	public Info Paragraph { get; set; }

	public class Info {
		[JsonProperty("rich_text")]
		public IEnumerable<RichTextBaseInput> RichText { get; set; }
	}
}
