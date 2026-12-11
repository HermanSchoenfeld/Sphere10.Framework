using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreatedByProperty : Property {
	public override PropertyType Type => PropertyType.CreatedBy;

	[JsonProperty("created_by")]
	public Dictionary<string, object> CreatedBy { get; set; }
}
