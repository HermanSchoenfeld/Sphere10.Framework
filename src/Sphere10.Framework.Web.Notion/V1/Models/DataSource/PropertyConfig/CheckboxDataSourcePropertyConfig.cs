using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CheckboxDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Checkbox;

	[JsonProperty("checkbox")]
	public Dictionary<string, object> Checkbox { get; set; }
}
