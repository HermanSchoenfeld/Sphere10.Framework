using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class SinglePropertyRelationInfo : RelationInfo {
	public override string Type => "single_property";

	[JsonProperty("single_property")]
	public Dictionary<string, object> SingleProperty { get; set; }
}
