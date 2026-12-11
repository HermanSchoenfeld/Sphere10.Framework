using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class LinkToPageUpdateBlock : UpdateBlock {
	[JsonProperty("link_to_page")]
	public ILinkToPage LinkToPage { get; set; }
}
