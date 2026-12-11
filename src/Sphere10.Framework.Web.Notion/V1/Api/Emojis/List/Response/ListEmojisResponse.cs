using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ListEmojisResponse : PaginatedList<CustomEmoji> {
	[JsonProperty("custom_emoji")]
	public Dictionary<string, object> CustomEmoji { get; set; }
}
