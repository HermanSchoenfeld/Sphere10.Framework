using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CheckboxProperty : Property {
	public override PropertyType Type => PropertyType.Checkbox;

	[JsonProperty("checkbox")]
	public Dictionary<string, object> Checkbox { get; set; }
}
