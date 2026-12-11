using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UniqueIdProperty : Property {
	public override PropertyType Type => PropertyType.UniqueId;

	[JsonProperty("unique_id")]
	public Dictionary<string, object> UniqueId { get; set; }
}
