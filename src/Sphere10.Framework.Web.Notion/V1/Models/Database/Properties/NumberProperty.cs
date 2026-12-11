using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class NumberProperty : Property {
	public override PropertyType Type => PropertyType.Number;

	[JsonProperty("number")]
	public Number Number { get; set; }
}

public class Number {
	[JsonProperty("format")]
	public string Format { get; set; }
}
