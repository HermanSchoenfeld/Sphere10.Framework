using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CheckboxDataSourcePropertyConfigRequest : DataSourcePropertyConfigRequest {
	[JsonProperty("type")]
	public override string Type => "checkbox";

	[JsonProperty("checkbox")]
	public IDictionary<string, object> Checkbox { get; set; }
}
