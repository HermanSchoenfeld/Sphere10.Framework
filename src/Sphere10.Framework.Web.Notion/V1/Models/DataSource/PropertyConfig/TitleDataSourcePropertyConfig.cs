using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class TitleDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Title;

	[JsonProperty("title")]
	public Dictionary<string, object> Title { get; set; }
}
