using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FormulaDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Formula;

	[JsonProperty("formula")]
	public FormulaResponse Formula { get; set; }
}

public class FormulaResponse {
	[JsonProperty("expression")]
	public string Expression { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
