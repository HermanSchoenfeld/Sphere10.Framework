using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class EquationUpdateBlock : UpdateBlock {
	[JsonProperty("equation")]
	public Info Equation { get; set; }

	public class Info {
		[JsonProperty("expression")]
		public string Expression { get; set; }
	}
}
