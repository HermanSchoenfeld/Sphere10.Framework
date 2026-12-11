using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ButtonDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Button;

	[JsonProperty("button")]
	public Dictionary<string, object> Button { get; set; }
}
