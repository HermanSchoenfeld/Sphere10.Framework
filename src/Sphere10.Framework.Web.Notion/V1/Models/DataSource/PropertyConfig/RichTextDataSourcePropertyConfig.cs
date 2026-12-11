using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RichTextDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.RichText;

	[JsonProperty("rich_text")]
	public Dictionary<string, object> RichText { get; set; }
}
