using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreatedTimeDataSourcePropertyConfigRequest : DataSourcePropertyConfigRequest {
	[JsonProperty("type")]
	public override string Type => "created_time";

	[JsonProperty("created_time")]
	public IDictionary<string, object> CreatedTime { get; set; }
}
