using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class EmailProperty : Property {
	public override PropertyType Type => PropertyType.Email;

	[JsonProperty("email")]
	public Dictionary<string, object> Email { get; set; }
}
