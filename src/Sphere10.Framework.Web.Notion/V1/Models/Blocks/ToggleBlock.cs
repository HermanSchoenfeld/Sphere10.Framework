using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ToggleBlock : Block, IColumnChildrenBlock, INonColumnBlock {
	[JsonProperty("toggle")]
	public Info Toggle { get; set; }

	public override BlockType Type => BlockType.Toggle;

	public class Info {
		[JsonProperty("rich_text")]
		public IEnumerable<RichTextBase> RichText { get; set; }

		[JsonProperty("color")]
		public Color? Color { get; set; }

		[JsonProperty("children")]
		public IEnumerable<INonColumnBlock> Children { get; set; }
	}
}
