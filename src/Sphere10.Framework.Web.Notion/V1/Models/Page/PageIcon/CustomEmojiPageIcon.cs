using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CustomEmojiPageIcon : IPageIcon {
	public string Type { get; set; } = PageIconTypes.CustomEmoji;

	[JsonProperty(PageIconTypes.CustomEmoji)]
	public CustomEmoji CustomEmoji { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
