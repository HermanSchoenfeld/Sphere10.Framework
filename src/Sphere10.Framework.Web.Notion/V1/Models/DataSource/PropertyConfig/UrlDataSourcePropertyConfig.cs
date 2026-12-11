using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UrlDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Url;

	[JsonProperty("url")]
	public Dictionary<string, object> Url { get; set; }
}
