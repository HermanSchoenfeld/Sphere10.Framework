using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class HeadingThreeUpdateBlock : UpdateBlock {
	[JsonProperty("heading_3")]
	[SuppressMessage("ReSharper", "InconsistentNaming")]
	public Info Heading_3 { get; set; }

	public class Info {
		[JsonProperty("rich_text")]
		public IEnumerable<RichTextBaseInput> RichText { get; set; }
	}
}
