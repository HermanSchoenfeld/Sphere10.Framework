using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ChildDatabaseBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("child_database")]
	public Info ChildDatabase { get; set; }

	public override BlockType Type => BlockType.ChildDatabase;

	public class Info {
		[JsonProperty("title")]
		public string Title { get; set; }
	}
}
