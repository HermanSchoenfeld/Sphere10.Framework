using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ChildDatabaseBlock : Block, IColumnChildrenBlock, INonColumnBlock {
	[JsonProperty("child_database")]
	public Info ChildDatabase { get; set; }

	public override BlockType Type => BlockType.ChildDatabase;

	public class Info {
		[JsonProperty("title")]
		public string Title { get; set; }
	}
}
