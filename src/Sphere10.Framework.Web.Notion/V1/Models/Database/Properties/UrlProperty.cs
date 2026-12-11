using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UrlProperty : Property {
	public override PropertyType Type => PropertyType.Url;

	[JsonProperty("url")]
	public Dictionary<string, object> Url { get; set; }
}
