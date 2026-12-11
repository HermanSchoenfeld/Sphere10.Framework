using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ButtonPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Button;

	[JsonProperty("button")]
	public ButtonValue Button { get; set; }

	public class ButtonValue { }
}
