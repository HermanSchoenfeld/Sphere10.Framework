using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class LinkToPageBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("link_to_page")]
	public ILinkToPage LinkToPage { get; set; }

	public override BlockType Type => BlockType.LinkToPage;
}
