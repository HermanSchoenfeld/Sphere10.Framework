using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class NumberDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Number;

	[JsonProperty("number")]
	public NumberResponse Number { get; set; }
}

public class NumberResponse {
	[JsonProperty("format")]
	public string Format { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
