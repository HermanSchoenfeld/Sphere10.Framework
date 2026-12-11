using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DateDataSourcePropertyConfigRequest : DataSourcePropertyConfigRequest {
	[JsonProperty("type")]
	public override string Type => "date";

	[JsonProperty("date")]
	public IDictionary<string, object> Date { get; set; }
}
