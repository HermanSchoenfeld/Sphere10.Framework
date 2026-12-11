using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DateDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Date;

	[JsonProperty("date")]
	public Dictionary<string, object> Date { get; set; }
}
