using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class TitleProperty : Property {
	public override PropertyType Type => PropertyType.Title;

	[JsonProperty("title")]
	public Dictionary<string, object> Title { get; set; }
}
