using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ButtonProperty : Property {
	public override PropertyType Type => PropertyType.Button;

	[JsonProperty("button")]
	public Dictionary<string, object> Button { get; set; }
}
