using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreatedTimeDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.CreatedTime;

	[JsonProperty("created_time")]
	public Dictionary<string, object> CreatedTime { get; set; }
}
