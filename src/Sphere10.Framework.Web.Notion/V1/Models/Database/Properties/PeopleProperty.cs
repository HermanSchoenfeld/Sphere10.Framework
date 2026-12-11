using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PeopleProperty : Property {
	public override PropertyType Type => PropertyType.People;

	[JsonProperty("people")]
	public Dictionary<string, object> People { get; set; }
}
