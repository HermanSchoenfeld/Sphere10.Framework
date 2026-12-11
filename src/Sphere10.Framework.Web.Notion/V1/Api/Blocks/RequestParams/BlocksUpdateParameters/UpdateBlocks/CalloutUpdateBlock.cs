using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CalloutUpdateBlock : UpdateBlock {
	[JsonProperty("callout")]
	public Info Callout { get; set; }

	public class Info {
		[JsonProperty("rich_text")]
		public IEnumerable<RichTextBaseInput> RichText { get; set; }

		[JsonProperty("icon")]
		public IPageIconRequest Icon { get; set; }
	}
}
