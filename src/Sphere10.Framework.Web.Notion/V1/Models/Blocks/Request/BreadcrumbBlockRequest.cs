using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class BreadcrumbBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("breadcrumb")]
	public Data Breadcrumb { get; set; }

	public override BlockType Type => BlockType.Breadcrumb;

	public class Data {
	}
}
