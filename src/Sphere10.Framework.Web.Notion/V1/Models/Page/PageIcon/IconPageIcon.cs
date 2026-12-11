using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class IconPageIcon : IPageIcon {
	public string Type { get; set; } = PageIconTypes.Icon;

	[JsonProperty(PageIconTypes.Icon)]
	public NotionIcon Icon { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
