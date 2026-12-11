using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DividerBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("divider")]
	public Data Divider { get; set; }

	public override BlockType Type => BlockType.Divider;

	public class Data {
	}
}
