using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DateProperty : Property {
	public override PropertyType Type => PropertyType.Date;

	[JsonProperty("date")]
	public Dictionary<string, object> Date { get; set; }
}
